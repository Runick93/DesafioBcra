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

### 5. Modelos de la situación crediticia del BCRA

**Decisión:** los modelos `SituacionCrediticia`, `PeriodoDeuda` y `EntidadDeuda` (en `DesafioBcra.Domain/Models`) se deserializan directamente de la respuesta de la API de la Central de Deudores.

**Origen:**
- El enunciado del desafío no describe la respuesta del BCRA. La estructura se tomó de una respuesta real de `GET /centraldedeudores/v1.0/deudas/{cuit}`:
  - `results` → `SituacionCrediticia` (`identificacion`, `denominacion`)
  - `periodos[]` → `PeriodoDeuda` (`periodo`)
  - `entidades[]` → `EntidadDeuda` (`entidad`, `situacion`, `fechaSit1`, `monto`, `diasAtrasoPago`, `refinanciaciones`, `recategorizacionOblig`, `situacionJuridica`, `irrecDisposicionTecnica`, `enRevision`, `procesoJud`)
- Los nombres de los tipos son propios (el BCRA no los define). Los nombres de las propiedades coinciden con los campos del BCRA, por eso no hay DTOs intermedios.
- `Situacion` es la clasificación del deudor (1 a 8, según la mora) y `FechaSit1` es la fecha de ingreso a esa situación. No se espera que venga vacía: si no hay situación de mora, la entidad no se informa. Aun así `FechaSit1` es `DateOnly?`, para que un dato faltante se vea como `null` y no como `0001-01-01`.

### 6. Cache de la situación crediticia: decorador sobre `IBcraClient`

**Decisión:** el cache se implementa como un decorador (`CachedBcraClient`, en `DesafioBcra.Infrastructure/Bcra`) que envuelve a `BcraClient` y usa `IMemoryCache`.

**Motivos:**
- `BcraClient` queda sin cache y se limita a hablar con el BCRA. El cache es una responsabilidad aparte.
- Se puede probar el cache con un `IBcraClient` falso y verificar que el segundo request al mismo CUIT no vuelve a llamar al BCRA.

**Comportamiento:**
- Clave por CUIT: `bcra:deudas:{cuit}`. Expiración absoluta de `CacheOptions.BcraExpirationSeconds`.
- Si el CUIT está en cache, se devuelve sin llamar al BCRA (se loguea `Cache HIT`). Si no, se llama al BCRA, se guarda y se devuelve (se loguea `Cache MISS`).
- Solo se cachean respuestas con datos. Un CUIT sin datos en el BCRA (404, que devuelve `null`) no se cachea, y tampoco los errores.

**Limitación conocida:** si dos requests del mismo CUIT llegan a la vez con el cache vacío, ambos llaman al BCRA. Evitarlo requeriría un lock por CUIT, que no se implementó.
