using DesafioBcra.Application.Services;
using DesafioBcra.Domain.Entities;
using DesafioBcra.Domain.Interfaces;
using DesafioBcra.Domain.Models;
using Moq;

namespace DesafioBcra.Tests.Unit;

public sealed class ClienteServiceTests
{
    private readonly Mock<IClienteRepository> _clienteRepo = new();
    private readonly Mock<ICuentaRepository> _cuentaRepo = new();
    private readonly Mock<IBcraClient> _bcraClient = new();
    private readonly ClienteService _sut;

    public ClienteServiceTests()
    {
        _sut = new ClienteService(_clienteRepo.Object, _cuentaRepo.Object, _bcraClient.Object);
    }

    /// <summary>
    /// Verifica que <see cref="ClienteService.ObtenerTodosAsync"/> mapee correctamente
    /// las entidades <see cref="Cliente"/> obtenidas del repositorio a <see cref="Application.DTOs.ClienteDto"/>.
    /// </summary>
    [Fact]
    public async Task ObtenerTodosAsync_MapeaClientesADto()
    {
        _clienteRepo.Setup(r => r.ObtenerTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new Cliente { Id = 1, Nombre = "Homero", Apellido = "Simpson", Cuit = "20301234567" },
                new Cliente { Id = 2, Nombre = "Marge", Apellido = "Simpson", Cuit = "27324567891" }
            ]);

        var result = await _sut.ObtenerTodosAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal("Homero", result[0].Nombre);
        Assert.Equal("20301234567", result[0].Cuit);
        Assert.Equal("Marge", result[1].Nombre);
    }

    /// <summary>
    /// Verifica que ante un CUIT con formato inválido (vacío, longitud distinta de 11 o con letras)
    /// se lance <see cref="ArgumentException"/> sin consultar la base de datos ni la API del BCRA.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345")]
    [InlineData("2030123456A")]
    [InlineData("203012345678")]
    public async Task ObtenerPorCuitAsync_CuitInvalido_LanzaArgumentException(string cuitInvalido)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.ObtenerPorCuitAsync(cuitInvalido));

        _clienteRepo.Verify(r => r.ObtenerPorCuitAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _bcraClient.Verify(b => b.ObtenerDeudasAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifica que si el CUIT no corresponde a ningún cliente registrado se devuelva <c>null</c>
    /// y no se realicen consultas innecesarias a cuentas ni al BCRA.
    /// </summary>
    [Fact]
    public async Task ObtenerPorCuitAsync_ClienteNoExiste_DevuelveNullSinConsultarBcra()
    {
        _clienteRepo.Setup(r => r.ObtenerPorCuitAsync("20301234567", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        var result = await _sut.ObtenerPorCuitAsync("20301234567");

        Assert.Null(result);
        _cuentaRepo.Verify(r => r.ObtenerPorClienteIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _bcraClient.Verify(b => b.ObtenerDeudasAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifica que para un cliente existente se arme el <see cref="Application.DTOs.ClienteDetalleDto"/>
    /// combinando sus cuentas locales con la situación crediticia devuelta por el BCRA.
    /// </summary>
    [Fact]
    public async Task ObtenerPorCuitAsync_ClienteExiste_DevuelveDetalleConCuentasYSituacionBcra()
    {
        const string cuit = "20301234567";
        _clienteRepo.Setup(r => r.ObtenerPorCuitAsync(cuit, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cliente { Id = 1, Nombre = "Homero", Apellido = "Simpson", Cuit = cuit });

        _cuentaRepo.Setup(r => r.ObtenerPorClienteIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Cuenta { Id = 10, IdCliente = 1, Numero = "000012345678", CodSucursal = "0001", Saldo = 5000.50m }]);

        _bcraClient.Setup(b => b.ObtenerDeudasAsync(cuit, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SituacionCrediticia(
                20301234567,
                "SIMPSON HOMERO",
                [
                    new PeriodoDeuda(
                        "202603",
                        [
                            new EntidadDeuda("BANCO SPRINGFIELD", 1, null, 150.5m, 0, false, false, false, false, false, false)
                        ])
                ]));

        var result = await _sut.ObtenerPorCuitAsync(cuit);

        Assert.NotNull(result);
        Assert.Equal("Homero", result.Nombre);
        Assert.Single(result.Cuentas);
        Assert.Equal(5000.50m, result.Cuentas[0].Saldo);
        Assert.NotNull(result.SituacionBcra);
        Assert.Equal("SIMPSON HOMERO", result.SituacionBcra.Denominacion);
        Assert.Single(result.SituacionBcra.Periodos);
        Assert.Equal("BANCO SPRINGFIELD", result.SituacionBcra.Periodos[0].Entidades[0].Entidad);
    }
}
