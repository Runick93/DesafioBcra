-- =============================================================================
-- masterSQL.sql
-- Script maestro idempotente para la creación y evolución del esquema SQLite.
-- Puede ejecutarse múltiples veces sin error ni duplicación de objetos.
--
-- Nota sobre evolución en motor productivo (ej. SQL Server):
-- SQLite soporta CREATE TABLE/INDEX IF NOT EXISTS pero tiene ALTER TABLE limitado.
-- En SQL Server, los cambios de estructura se expresan con ALTERs condicionales
-- consultando el catálogo del sistema (sys.columns / INFORMATION_SCHEMA.COLUMNS),
-- por ejemplo:
--   IF NOT EXISTS (
--       SELECT 1 FROM sys.columns
--       WHERE object_id = OBJECT_ID('dbo.Clientes') AND name = 'email'
--   )
--   BEGIN
--       ALTER TABLE dbo.Clientes ADD email VARCHAR(255) NULL;
--   END
-- =============================================================================

PRAGMA foreign_keys = ON;
-- =============================================================================
-- Creación de tablas principales
-- =============================================================================
CREATE TABLE IF NOT EXISTS Clientes (
    id          INTEGER      PRIMARY KEY AUTOINCREMENT,
    nombre      VARCHAR(255) NOT NULL,
    apellido    VARCHAR(255) NOT NULL,
    cuit        VARCHAR(11)  NOT NULL UNIQUE,
    created_at  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at  DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS Cuentas (
    id          INTEGER        PRIMARY KEY AUTOINCREMENT,
    idCliente   INTEGER        NOT NULL,
    numero      VARCHAR(12)    NOT NULL,
    codSucursal VARCHAR(4)     NOT NULL,
    saldo       DECIMAL(18,2)  NOT NULL DEFAULT 0,
    created_at  DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at  DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Cuentas_Clientes FOREIGN KEY (idCliente) REFERENCES Clientes (id),
    CONSTRAINT UQ_Cuentas_Sucursal_Numero UNIQUE (codSucursal, numero)
);

CREATE TABLE IF NOT EXISTS Movimientos (
    id          INTEGER        PRIMARY KEY AUTOINCREMENT,
    idCuenta    INTEGER        NOT NULL,
    fecha       DATETIME       NOT NULL,
    tipo        VARCHAR(50)    NOT NULL,
    descripcion VARCHAR(50)    NOT NULL,
    importe     DECIMAL(18,2)  NOT NULL,
    created_at  DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at  DATETIME       NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT FK_Movimientos_Cuentas FOREIGN KEY (idCuenta) REFERENCES Cuentas (id)
);

-- =============================================================================
-- Índices sobre claves foráneas (SQLite no los crea automáticamente)
-- =============================================================================
CREATE INDEX IF NOT EXISTS IX_Cuentas_idCliente ON Cuentas (idCliente);
CREATE INDEX IF NOT EXISTS IX_Movimientos_idCuenta ON Movimientos (idCuenta);
