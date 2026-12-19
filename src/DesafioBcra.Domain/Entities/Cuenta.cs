namespace DesafioBcra.Domain.Entities;

public class Cuenta
{
    public int Id { get; set; }
    public int IdCliente { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string CodSucursal { get; set; } = string.Empty;
    public decimal Saldo { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<Movimiento> Movimientos { get; set; } = [];
}
