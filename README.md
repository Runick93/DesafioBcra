# Desafío BCRA – Backend .NET 10

API REST en .NET 10 con arquitectura por capas (Domain / Application / Infrastructure / Api) que consulta datos locales en SQLite y la situación crediticia en la API pública del BCRA.

## Decisiones de diseño

### 1. Acceso a datos: Dapper en lugar de Entity Framework

**Decisión:** se usa Dapper (sobre `Microsoft.Data.Sqlite`) para el acceso a datos.

**Motivos:**
- La principal ventaja de EF Core para este caso sería el manejo de esquema con *migrations*, pero el desafío lo prohíbe: el esquema se gestiona con scripts SQL versionados (`masterSQL.sql`), sin EF Migrations ni `EnsureCreated()`.
- Sin esa ventaja, EF Core pierde gran parte de su sentido y resulta un framework pesado para lo que se necesita (change tracking, modelo de entidades, configuración del `DbContext`).
- Las consultas previstas son simples (listados, búsqueda por CUIT, cuenta con sus movimientos), por lo que SQL explícito con Dapper las cubre sin dificultad.
- Dapper deja el SQL visible y bajo control, lo que facilita la revisión por DBAs y el log de las queries ejecutadas.
- EF Core en modo database-first sería posible, pero agrega peso y complejidad (mapeo, `DbContext`) sin aportar valor real en este alcance.
