using System.Data;
using System.Globalization;
using Dapper;

namespace DesafioBcra.Infrastructure.Persistence;

/// <summary>
/// TypeHandler de Dapper para columnas DECIMAL en SQLite.
/// SQLite devuelve valores enteros como Int64 y decimales como Double en la misma columna,
/// lo que provoca InvalidCastException en el deserializador por defecto de Dapper.
/// </summary>
internal sealed class SqliteDecimalTypeHandler : SqlMapper.TypeHandler<decimal>
{
    public override void SetValue(IDbDataParameter parameter, decimal value)
    {
        parameter.Value = value;
    }

    public override decimal Parse(object value)
    {
        return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }
}
