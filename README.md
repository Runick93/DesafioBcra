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

### 2. Índices sobre las claves foráneas

**Decisión:** se crean índices sobre `Cuentas.idCliente` y `Movimientos.idCuenta`.

**Motivos:**
- La clave primaria solo indexa su propia columna: `Clientes.id` queda indexado, pero `Cuentas.idCliente` no, y SQLite no indexa las claves foráneas automáticamente.
- Las consultas previstas (cuentas de un cliente, movimientos de una cuenta) filtran por esas columnas. Sin índice, cada una recorre la tabla completa.

### 3. Integridad referencial: `PRAGMA foreign_keys = ON`

**Decisión:** se activa `PRAGMA foreign_keys = ON` en cada conexión a SQLite.

**Motivos:**
- SQLite declara las claves foráneas pero no las hace cumplir salvo que se active el pragma, y el ajuste vale por conexión.
- Con el pragma, la base rechaza un movimiento de una cuenta inexistente e impide borrar un cliente que tiene cuentas. Sin él, la relación del modelo quedaría solo como documentación.
- Implica que el seed debe insertar en orden: clientes, cuentas y movimientos.

### 4. Seed idempotente: `INSERT OR IGNORE` con ids fijos

**Decisión:** `seed.sql` inserta los datos con ids fijos y `INSERT OR IGNORE`.

**Motivos:**
- El seed debe poder ejecutarse varias veces sin error. Sin esto, la segunda corrida chocaría con la clave primaria y fallaría.
- Con `INSERT OR IGNORE`, SQLite omite las filas que ya existen y continúa. Los ids fijos permiten identificar qué fila ya está cargada.
