-- =============================================================================
-- seed.sql
-- Datos iniciales idempotentes para SQLite.
-- Usa ids fijos e INSERT OR IGNORE para poder ejecutarse múltiples veces sin error.
-- Orden de inserción respetando integridad referencial: Clientes -> Cuentas -> Movimientos.
-- =============================================================================

PRAGMA foreign_keys = ON;

-- -----------------------------------------------------------------------------
-- Clientes
-- -----------------------------------------------------------------------------
INSERT OR IGNORE INTO Clientes (id, nombre, apellido, cuit, created_at, updated_at) VALUES
    (1, 'Homero',  'Simpson',   '20301234567', '2026-01-10 09:00:00', '2026-01-10 09:00:00'),
    (2, 'Marge',   'Simpson',   '27324567891', '2026-01-15 10:30:00', '2026-01-15 10:30:00'),
    (3, 'Ned',     'Flanders',  '20289876543', '2026-02-01 11:15:00', '2026-02-01 11:15:00'),
    (4, 'Leandro', 'Quinteros', '20373684199', '2026-02-10 09:00:00', '2026-02-10 09:00:00');

-- -----------------------------------------------------------------------------
-- Cuentas
-- -----------------------------------------------------------------------------
INSERT OR IGNORE INTO Cuentas (id, idCliente, numero, codSucursal, saldo, created_at, updated_at) VALUES
    (1, 1, '000012345678', '0001', 1250000.50, '2026-01-10 09:05:00', '2026-03-05 14:20:00'),
    (2, 1, '000087654321', '0001',  320000.00, '2026-01-10 09:10:00', '2026-03-02 18:00:00'),
    (3, 2, '000055512345', '0012',  845500.00, '2026-01-15 10:35:00', '2026-03-04 12:10:00'),
    (4, 3, '000099988877', '0005',  150000.00, '2026-02-01 11:20:00', '2026-03-01 16:45:00'),
    (5, 4, '000044433322', '0001',  520000.00, '2026-02-10 09:05:00', '2026-03-06 10:00:00');

-- -----------------------------------------------------------------------------
-- Movimientos
-- -----------------------------------------------------------------------------
INSERT OR IGNORE INTO Movimientos (id, idCuenta, fecha, tipo, descripcion, importe, created_at, updated_at) VALUES
    -- Cuenta 1 (Homero Simpson)
    (1,  1, '2026-03-01 08:00:00', 'HABERES / SUELDO ACREDITADO',             'Sueldo Planta Nuclear de Springfield',  1500000.00, '2026-03-01 08:00:00', '2026-03-01 08:00:00'),
    (2,  1, '2026-03-02 13:15:00', 'COMPRA TARJETA DE DÉBITO',                'Taberna de Moe',                         -85499.50, '2026-03-02 13:15:00', '2026-03-02 13:15:00'),
    (3,  1, '2026-03-03 10:00:00', 'PAGO DE SERVICIOS (DEBITO AUTOMÁTICO)',   'Kwik-E-Mart suscripción rosquillas',     -42500.00, '2026-03-03 10:00:00', '2026-03-03 10:00:00'),
    (4,  1, '2026-03-05 14:20:00', 'TRANSFERENCIA EMITIDA',                   'Deuda a Barney Gumble',                 -122000.00, '2026-03-05 14:20:00', '2026-03-05 14:20:00'),

    -- Cuenta 2 (Homero Simpson)
    (5,  2, '2026-02-20 11:00:00', 'DEPÓSITO EN EFECTIVO',                    'Venta de grasa usada',                   200000.00, '2026-02-20 11:00:00', '2026-02-20 11:00:00'),
    (6,  2, '2026-03-02 18:00:00', 'ACREDITACIÓN DE PLAZO FIJO',              'Vencimiento PF Banco de Springfield',    120000.00, '2026-03-02 18:00:00', '2026-03-02 18:00:00'),

    -- Cuenta 3 (Marge Simpson)
    (7,  3, '2026-03-01 09:30:00', 'TRANSFERENCIA RECIBIDA',                  'Ventas de Pretzel Wagon',                950000.00, '2026-03-01 09:30:00', '2026-03-01 09:30:00'),
    (8,  3, '2026-03-03 17:40:00', 'EXTRACCIÓN EN EFECTIVO (CAJERO)',         'Cajero automático Centro Comercial',     -50000.00, '2026-03-03 17:40:00', '2026-03-03 17:40:00'),
    (9,  3, '2026-03-04 12:10:00', 'DÉBITO AUTOMÁTICO TARJETA DE CRÉDITO',    'Resumen compras Try-N-Save',             -54500.00, '2026-03-04 12:10:00', '2026-03-04 12:10:00'),

    -- Cuenta 4 (Ned Flanders)
    (10, 4, '2026-02-25 15:00:00', 'DEPÓSITO EN EFECTIVO',                    'Recaudación Leftorium',                  250000.00, '2026-02-25 15:00:00', '2026-02-25 15:00:00'),
    (11, 4, '2026-03-01 16:45:00', 'PAGO DE PRÉSTAMO (CUOTA)',                'Cuota 3/12 ampliación Leftorium',       -100000.00, '2026-03-01 16:45:00', '2026-03-01 16:45:00'),

    -- Cuenta 5 (Leandro Quinteros)
    (12, 5, '2026-03-01 08:30:00', 'HABERES / SUELDO ACREDITADO',             'Acreditación de haberes',                600000.00, '2026-03-01 08:30:00', '2026-03-01 08:30:00'),
    (13, 5, '2026-03-06 10:00:00', 'COMPRA TARJETA DE DÉBITO',                'Supermercado',                           -80000.00, '2026-03-06 10:00:00', '2026-03-06 10:00:00');
