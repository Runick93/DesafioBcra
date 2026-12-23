using DesafioBcra.Application.Services;
using DesafioBcra.Domain.Entities;
using DesafioBcra.Domain.Interfaces;
using Moq;

namespace DesafioBcra.Tests.Unit;

public sealed class CuentaServiceTests
{
    private readonly Mock<ICuentaRepository> _cuentaRepo = new();
    private readonly CuentaService _sut;

    public CuentaServiceTests()
    {
        _sut = new CuentaService(_cuentaRepo.Object);
    }

    /// <summary>
    /// Verifica que un identificador de cuenta menor o igual a cero lance <see cref="ArgumentException"/>
    /// sin consultar el repositorio.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task ObtenerPorIdConMovimientosAsync_IdInvalido_LanzaArgumentException(int idInvalido)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.ObtenerPorIdConMovimientosAsync(idInvalido));
        _cuentaRepo.Verify(r => r.ObtenerPorIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Verifica que si la cuenta solicitada no existe en la base se devuelva <c>null</c>.
    /// </summary>
    [Fact]
    public async Task ObtenerPorIdConMovimientosAsync_CuentaNoExiste_DevuelveNull()
    {
        _cuentaRepo.Setup(r => r.ObtenerPorIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cuenta?)null);

        var result = await _sut.ObtenerPorIdConMovimientosAsync(99);

        Assert.Null(result);
    }

    /// <summary>
    /// Verifica que para una cuenta existente se devuelva el <see cref="Application.DTOs.CuentaDetalleDto"/>
    /// con todos sus movimientos correctamente mapeados.
    /// </summary>
    [Fact]
    public async Task ObtenerPorIdConMovimientosAsync_CuentaExiste_MapeaCuentaYMovimientos()
    {
        var fecha = new DateTime(2026, 3, 1, 8, 0, 0);
        _cuentaRepo.Setup(r => r.ObtenerPorIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Cuenta { Id = 1, IdCliente = 1, Numero = "000012345678", CodSucursal = "0001", Saldo = 1000m });

        _cuentaRepo.Setup(r => r.ObtenerMovimientosPorCuentaIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new Movimiento { Id = 1, IdCuenta = 1, Fecha = fecha, Tipo = "DEPÓSITO", Descripcion = "Inicial", Importe = 1000m }
            ]);

        var result = await _sut.ObtenerPorIdConMovimientosAsync(1);

        Assert.NotNull(result);
        Assert.Equal("000012345678", result.Numero);
        Assert.Single(result.Movimientos);
        Assert.Equal(1000m, result.Movimientos[0].Importe);
        Assert.Equal(fecha, result.Movimientos[0].Fecha);
    }
}
