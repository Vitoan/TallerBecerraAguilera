-- =========================================================================
-- Base de Datos Limpia: Taller Mecánico (TallerBecerraAguilera)
-- Motor: MySQL / MariaDB (XAMPP - Puerto 3306)
-- Alineada 100% con ApplicationDbContext y Migration 20260708184210_InitialRefactor
-- =========================================================================

SET NAMES utf8mb4;

DROP DATABASE IF EXISTS `taller_mecanico_db`;
CREATE DATABASE `taller_mecanico_db`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `taller_mecanico_db`;

-- -------------------------------------------------------------------------
-- Historial de Migraciones EF Core (evita conflictos al iniciar Program.cs)
-- -------------------------------------------------------------------------
CREATE TABLE `__efmigrationshistory` (
  `MigrationId` varchar(150) NOT NULL,
  `ProductVersion` varchar(32) NOT NULL,
  PRIMARY KEY (`MigrationId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `__efmigrationshistory` (`MigrationId`, `ProductVersion`) VALUES
('20260708184210_InitialRefactor', '8.0.17'),
('20261129161657_UniqueUsuarioEmail', '8.0.17');

-- -------------------------------------------------------------------------
-- 1. Tabla: usuario
-- -------------------------------------------------------------------------
CREATE TABLE `usuario` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `email` varchar(255) NOT NULL,
  `password_hash` varchar(255) NOT NULL,
  `rol` longtext NOT NULL,
  `avatar_path` varchar(500) DEFAULT '/uploads/avatars/default.jpg',
  `created_at` datetime(6) DEFAULT NULL,
  `updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `IX_usuario_email` (`email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 2. Tabla: empleado (Relación 1:1 opcional con usuario)
-- -------------------------------------------------------------------------
CREATE TABLE `empleado` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(100) NOT NULL,
  `Apellido` varchar(100) NOT NULL,
  `Dni` varchar(20) DEFAULT NULL,
  `Telefono` varchar(20) DEFAULT NULL,
  `usuario_id` int(11) DEFAULT NULL,
  `created_at` datetime(6) DEFAULT NULL,
  `updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_empleado_Dni` (`Dni`),
  UNIQUE KEY `IX_empleado_usuario_id` (`usuario_id`),
  CONSTRAINT `FK_empleado_usuario_usuario_id` FOREIGN KEY (`usuario_id`) REFERENCES `usuario` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 3. Tabla: cliente
-- -------------------------------------------------------------------------
CREATE TABLE `cliente` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(100) NOT NULL,
  `Apellido` varchar(100) NOT NULL,
  `Dni` varchar(20) NOT NULL,
  `Telefono` varchar(20) DEFAULT NULL,
  `Email` varchar(255) DEFAULT NULL,
  `Created_at` datetime(6) DEFAULT NULL,
  `Updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_cliente_Dni` (`Dni`),
  KEY `IX_cliente_Email` (`Email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 4. Tabla: vehiculo (Relación 1:N con cliente)
-- -------------------------------------------------------------------------
CREATE TABLE `vehiculo` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `patente` varchar(10) NOT NULL,
  `marca` varchar(50) NOT NULL,
  `modelo` varchar(50) NOT NULL,
  `anio` int(11) NOT NULL,
  `tipo` int(11) NOT NULL,
  `observaciones` longtext DEFAULT NULL,
  `cliente_id` int(11) NOT NULL,
  `created_at` datetime(6) DEFAULT NULL,
  `updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `IX_vehiculo_patente` (`patente`),
  KEY `IX_vehiculo_cliente_id` (`cliente_id`),
  CONSTRAINT `FK_vehiculo_cliente_cliente_id` FOREIGN KEY (`cliente_id`) REFERENCES `cliente` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 5. Tabla: herramienta
-- -------------------------------------------------------------------------
CREATE TABLE `herramienta` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Codigo` varchar(50) NOT NULL,
  `Nombre` varchar(100) NOT NULL,
  `Estado` int(11) NOT NULL,
  `Ubicacion` varchar(100) DEFAULT NULL,
  `Created_at` datetime(6) DEFAULT NULL,
  `Updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_herramienta_Codigo` (`Codigo`),
  KEY `IX_herramienta_Estado` (`Estado`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 6. Tabla: ImagenHerramienta (Relación 1:N con herramienta - Subida de archivos)
-- -------------------------------------------------------------------------
CREATE TABLE `ImagenHerramienta` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `HerramientaId` int(11) NOT NULL,
  `Url` longtext NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_ImagenHerramienta_HerramientaId` (`HerramientaId`),
  CONSTRAINT `FK_ImagenHerramienta_herramienta_HerramientaId` FOREIGN KEY (`HerramientaId`) REFERENCES `herramienta` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 7. Tabla: proveedor (ABM con Vue.js + Axios)
-- -------------------------------------------------------------------------
CREATE TABLE `proveedor` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(100) NOT NULL,
  `Contacto` varchar(100) DEFAULT NULL,
  `Telefono` varchar(20) DEFAULT NULL,
  `Condiciones_compra` longtext DEFAULT NULL,
  `Created_at` datetime(6) DEFAULT NULL,
  `Updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `IX_proveedor_Nombre` (`Nombre`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 8. Tabla: repuesto (Relación 1:N con proveedor)
-- -------------------------------------------------------------------------
CREATE TABLE `repuesto` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `codigo` varchar(50) NOT NULL,
  `descripcion` varchar(200) NOT NULL,
  `precio_unitario` decimal(10,2) NOT NULL,
  `cantidad_stock` int(11) NOT NULL,
  `stock_minimo` int(11) NOT NULL,
  `proveedor_id` int(11) DEFAULT NULL,
  `created_at` datetime(6) DEFAULT NULL,
  `updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `IX_repuesto_proveedor_id` (`proveedor_id`),
  CONSTRAINT `FK_repuesto_proveedor_proveedor_id` FOREIGN KEY (`proveedor_id`) REFERENCES `proveedor` (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 9. Tabla: ordenes_trabajo (Relación 1:N con vehiculo y empleado)
-- -------------------------------------------------------------------------
CREATE TABLE `ordenes_trabajo` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `descripcion_falla` longtext NOT NULL,
  `fecha_ingreso` datetime(6) NOT NULL,
  `fecha_estimada_entrega` datetime(6) DEFAULT NULL,
  `Estado` int(11) NOT NULL,
  `horas_estimadas` decimal(5,2) DEFAULT NULL,
  `vehiculo_id` int(11) NOT NULL,
  `empleado_id` int(11) NOT NULL,
  `created_at` datetime(6) DEFAULT NULL,
  `updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_ordenes_trabajo_vehiculo_id` (`vehiculo_id`),
  KEY `IX_ordenes_trabajo_empleado_id` (`empleado_id`),
  CONSTRAINT `FK_ordenes_trabajo_vehiculo_vehiculo_id` FOREIGN KEY (`vehiculo_id`) REFERENCES `vehiculo` (`id`) ON DELETE CASCADE,
  CONSTRAINT `FK_ordenes_trabajo_empleado_empleado_id` FOREIGN KEY (`empleado_id`) REFERENCES `empleado` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 10. Tabla: pedidos_repuestos (Relación 1:N con proveedor y empleado)
-- -------------------------------------------------------------------------
CREATE TABLE `pedidos_repuestos` (
  `Id` int(11) NOT NULL AUTO_INCREMENT,
  `fecha_pedido` datetime(6) NOT NULL,
  `Estado` int(11) NOT NULL,
  `proveedor_id` int(11) NOT NULL,
  `empleado_id` int(11) NOT NULL,
  `Created_at` datetime(6) DEFAULT NULL,
  `Updated_at` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_pedidos_repuestos_Estado` (`Estado`),
  KEY `IX_pedidos_repuestos_proveedor_id` (`proveedor_id`),
  KEY `IX_pedidos_repuestos_empleado_id` (`empleado_id`),
  CONSTRAINT `FK_pedidos_repuestos_proveedor_proveedor_id` FOREIGN KEY (`proveedor_id`) REFERENCES `proveedor` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_pedidos_repuestos_empleado_empleado_id` FOREIGN KEY (`empleado_id`) REFERENCES `empleado` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 11. Tabla: pedido_repuestos (Relación N:N entre pedido y repuesto - Clave compuesta)
-- -------------------------------------------------------------------------
CREATE TABLE `pedido_repuestos` (
  `pedido_id` int(11) NOT NULL,
  `repuesto_id` int(11) NOT NULL,
  `cantidad_solicitada` int(11) NOT NULL,
  `cantidad_recibida` int(11) NOT NULL,
  PRIMARY KEY (`pedido_id`, `repuesto_id`),
  KEY `IX_pedido_repuestos_repuesto_id` (`repuesto_id`),
  CONSTRAINT `FK_pedido_repuestos_pedidos_repuestos_pedido_id` FOREIGN KEY (`pedido_id`) REFERENCES `pedidos_repuestos` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_pedido_repuestos_repuesto_repuesto_id` FOREIGN KEY (`repuesto_id`) REFERENCES `repuesto` (`id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 12. Tabla: ot_repuestos (Repuestos consumidos por Orden de Trabajo)
-- -------------------------------------------------------------------------
CREATE TABLE `ot_repuestos` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `ot_id` int(11) NOT NULL,
  `repuesto_id` int(11) NOT NULL,
  `empleado_id` int(11) NOT NULL,
  `cantidad_usada` int(11) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `IX_ot_repuestos_ot_id_repuesto_id` (`ot_id`, `repuesto_id`),
  KEY `IX_ot_repuestos_repuesto_id` (`repuesto_id`),
  KEY `IX_ot_repuestos_empleado_id` (`empleado_id`),
  CONSTRAINT `FK_ot_repuestos_ordenes_trabajo_ot_id` FOREIGN KEY (`ot_id`) REFERENCES `ordenes_trabajo` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_ot_repuestos_repuesto_repuesto_id` FOREIGN KEY (`repuesto_id`) REFERENCES `repuesto` (`id`) ON DELETE CASCADE,
  CONSTRAINT `FK_ot_repuestos_empleado_empleado_id` FOREIGN KEY (`empleado_id`) REFERENCES `empleado` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- -------------------------------------------------------------------------
-- 13. Tabla: ot_herramientas (Préstamos de herramientas por Orden de Trabajo)
-- -------------------------------------------------------------------------
CREATE TABLE `ot_herramientas` (
  `id` int(11) NOT NULL AUTO_INCREMENT,
  `ot_id` int(11) NOT NULL,
  `herramienta_id` int(11) NOT NULL,
  `empleado_id` int(11) NOT NULL,
  `fecha_prestamo` datetime(6) NOT NULL,
  `fecha_devolucion` datetime(6) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `IX_ot_herramientas_ot_id` (`ot_id`),
  KEY `IX_ot_herramientas_herramienta_id` (`herramienta_id`),
  KEY `IX_ot_herramientas_empleado_id` (`empleado_id`),
  CONSTRAINT `FK_ot_herramientas_ordenes_trabajo_ot_id` FOREIGN KEY (`ot_id`) REFERENCES `ordenes_trabajo` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_ot_herramientas_herramienta_herramienta_id` FOREIGN KEY (`herramienta_id`) REFERENCES `herramienta` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_ot_herramientas_empleado_empleado_id` FOREIGN KEY (`empleado_id`) REFERENCES `empleado` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- =========================================================================
-- DATOS SEMILLA (SEED DATA) PARA DEMOSTRACIÓN Y DEFENSA
-- Nota: Los usuarios admin@taller.com (Admin123!) y empleado@taller.com (Mec123!)
-- se crean/verifican automáticamente al iniciar la app en Program.cs con
-- PasswordHasher<Usuario> y se vinculan a los empleados 1 y 2.
-- =========================================================================

INSERT INTO `empleado` (`Id`, `Nombre`, `Apellido`, `Dni`, `Telefono`, `usuario_id`, `created_at`, `updated_at`) VALUES
(1, 'Admin', 'Taller', '11111111', '2664-000001', NULL, NOW(), NOW()),
(2, 'Juan', 'Pérez', '30123456', '2664-123456', NULL, NOW(), NOW()),
(3, 'Martín', 'Becerra', '47266622', '2664-304069', NULL, NOW(), NOW());

INSERT INTO `cliente` (`Id`, `Nombre`, `Apellido`, `Dni`, `Telefono`, `Email`, `Created_at`, `Updated_at`) VALUES
(1, 'Carlos', 'López', '12345678', '2664-111111', 'carlos@cliente.com', NOW(), NOW()),
(2, 'Ana', 'Gómez', '22334455', '2664-222222', 'ana@cliente.com', NOW(), NOW()),
(3, 'Lucía', 'Fernández', '35667788', '2664-333333', 'lucia@cliente.com', NOW(), NOW());

INSERT INTO `vehiculo` (`id`, `patente`, `marca`, `modelo`, `anio`, `tipo`, `observaciones`, `cliente_id`, `created_at`, `updated_at`) VALUES
(1, 'ABC123', 'Toyota', 'Corolla', 2020, 0, 'Service cada 10.000 km', 1, NOW(), NOW()),
(2, 'DEF456', 'Fiat', 'Cronos', 2022, 0, 'Ruido en frenos delanteros', 2, NOW(), NOW()),
(3, 'AA411LL', 'Chevrolet', 'Onix LTZ', 2018, 0, 'Sin observaciones previas', 3, NOW(), NOW()),
(4, 'AE902KM', 'Ford', 'Ranger', 2021, 1, 'Uso en ruta', 1, NOW(), NOW());

INSERT INTO `proveedor` (`Id`, `Nombre`, `Contacto`, `Telefono`, `Condiciones_compra`, `Created_at`, `Updated_at`) VALUES
(1, 'AutoParts SRL', 'ventas@autoparts.com', '2664-444444', 'Pago a 30 días', NOW(), NOW()),
(2, 'Repuestos San Luis', 'pedidos@repuestossl.com', '2664-555555', 'Contado 10% descuento', NOW(), NOW()),
(3, 'Frenos del Centro', 'contacto@frenoscentro.com', '2664-666666', 'Cheque a 30 días', NOW(), NOW());

INSERT INTO `repuesto` (`id`, `codigo`, `descripcion`, `precio_unitario`, `cantidad_stock`, `stock_minimo`, `proveedor_id`, `created_at`, `updated_at`) VALUES
(1, 'R001', 'Filtro de aceite Toyota', 15000.00, 14, 5, 1, NOW(), NOW()),
(2, 'R002', 'Pastillas de freno Fiat Cronos', 45000.00, 8, 3, 3, NOW(), NOW()),
(3, 'R003', 'Bujía NGK Iridium', 18500.00, 2, 6, 2, NOW(), NOW()),
(4, 'R004', 'Correa de distribución Chevrolet', 62000.00, 3, 5, 1, NOW(), NOW()),
(5, 'R005', 'Aceite Sintético 5W30 x 4L', 54000.00, 12, 4, 2, NOW(), NOW());

INSERT INTO `herramienta` (`Id`, `Codigo`, `Nombre`, `Estado`, `Ubicacion`, `Created_at`, `Updated_at`) VALUES
(1, 'H001', 'Llave dinamométrica 1/2', 0, 'Estante A1', NOW(), NOW()),
(2, 'H002', 'Extractor de bujías', 1, 'Cajón B2', NOW(), NOW()),
(3, 'H003', 'Scanner OBD2 Bluetooth', 0, 'Armario Diagnóstico', NOW(), NOW()),
(4, 'H004', 'Gato hidráulico 3 toneladas', 0, 'Sector Elevadores', NOW(), NOW());

INSERT INTO `ordenes_trabajo` (`Id`, `descripcion_falla`, `fecha_ingreso`, `fecha_estimada_entrega`, `Estado`, `horas_estimadas`, `vehiculo_id`, `empleado_id`, `created_at`, `updated_at`) VALUES
(1, 'Service completo: cambio de aceite y filtro', DATE_SUB(NOW(), INTERVAL 15 DAY), DATE_SUB(NOW(), INTERVAL 14 DAY), 3, 2.50, 1, 2, NOW(), NOW()),
(2, 'Cambio de pastillas de freno delanteras y purgado', DATE_SUB(NOW(), INTERVAL 2 DAY), DATE_ADD(NOW(), INTERVAL 1 DAY), 1, 3.00, 2, 2, NOW(), NOW()),
(3, 'Control de pérdida de refrigerante y escaneo', NOW(), DATE_ADD(NOW(), INTERVAL 3 DAY), 0, 2.00, 3, 3, NOW(), NOW());

INSERT INTO `ot_repuestos` (`id`, `ot_id`, `repuesto_id`, `empleado_id`, `cantidad_usada`) VALUES
(1, 1, 1, 2, 1),
(2, 1, 5, 2, 1),
(3, 2, 2, 2, 1);

INSERT INTO `ot_herramientas` (`id`, `ot_id`, `herramienta_id`, `empleado_id`, `fecha_prestamo`, `fecha_devolucion`) VALUES
(1, 2, 2, 2, DATE_SUB(NOW(), INTERVAL 1 DAY), NULL);

INSERT INTO `pedidos_repuestos` (`Id`, `fecha_pedido`, `Estado`, `proveedor_id`, `empleado_id`, `Created_at`, `Updated_at`) VALUES
(1, DATE_SUB(NOW(), INTERVAL 5 DAY), 1, 1, 1, NOW(), NOW()),
(2, NOW(), 0, 2, 2, NOW(), NOW());

INSERT INTO `pedido_repuestos` (`pedido_id`, `repuesto_id`, `cantidad_solicitada`, `cantidad_recibida`) VALUES
(1, 1, 10, 10),
(2, 3, 8, 0),
(2, 4, 4, 0);
