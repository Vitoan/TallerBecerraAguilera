using System.Data.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Data;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Services
{
    public sealed class DemoDataService : IDemoDataService
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<Usuario> _hasher;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DemoDataService> _logger;

        // Orden seguro de borrado (hijos -> padres) para MySQL/MariaDB (SQL constante sin interpolación)
        private static readonly string[] DeleteOrderSql =
        {
            "DELETE FROM `ot_repuestos`;",
            "DELETE FROM `ot_herramientas`;",
            "DELETE FROM `pedido_repuestos`;",
            "DELETE FROM `imagenherramienta`;",
            "DELETE FROM `ordenes_trabajo`;",
            "DELETE FROM `pedidos_repuestos`;",
            "DELETE FROM `repuesto`;",
            "DELETE FROM `vehiculo`;",
            "DELETE FROM `herramienta`;",
            "DELETE FROM `empleado`;",
            "DELETE FROM `usuario`;",
            "DELETE FROM `cliente`;",
            "DELETE FROM `proveedor`;"
        };

        // Tablas con AUTO_INCREMENT en MySQL (se excluye pedido_repuestos por tener PK compuesta)
        private static readonly string[] ResetAutoIncrementSql =
        {
            "ALTER TABLE `usuario` AUTO_INCREMENT = 1;",
            "ALTER TABLE `empleado` AUTO_INCREMENT = 1;",
            "ALTER TABLE `cliente` AUTO_INCREMENT = 1;",
            "ALTER TABLE `proveedor` AUTO_INCREMENT = 1;",
            "ALTER TABLE `vehiculo` AUTO_INCREMENT = 1;",
            "ALTER TABLE `herramienta` AUTO_INCREMENT = 1;",
            "ALTER TABLE `imagenherramienta` AUTO_INCREMENT = 1;",
            "ALTER TABLE `repuesto` AUTO_INCREMENT = 1;",
            "ALTER TABLE `ordenes_trabajo` AUTO_INCREMENT = 1;",
            "ALTER TABLE `ot_repuestos` AUTO_INCREMENT = 1;",
            "ALTER TABLE `ot_herramientas` AUTO_INCREMENT = 1;",
            "ALTER TABLE `pedidos_repuestos` AUTO_INCREMENT = 1;"
        };

        // PNG 1x1 válidos de distintos colores (pocos bytes, sin dependencias externas)
        private static readonly byte[] PngBlue = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPj/HwADBwIAMCbHYQAAAABJRU5ErkJggg==");
        private static readonly byte[] PngGreen = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M/wHwAEBgIApD5fRAAAAABJRU5ErkJggg==");
        private static readonly byte[] PngAmber = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        private static readonly byte[] PngSlate = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNMTk7+DwAEiQHr8x9pZQAAAABJRU5ErkJggg==");

        public DemoDataService(
            ApplicationDbContext context,
            PasswordHasher<Usuario> hasher,
            IConfiguration config,
            IWebHostEnvironment env,
            ILogger<DemoDataService> logger)
        {
            _context = context;
            _hasher = hasher;
            _config = config;
            _env = env;
            _logger = logger;
        }

        public bool IsDemoModeEnabled => _config.GetValue<bool>("DemoMode:Enabled");

        public async Task<DemoSummary> GetCurrentSummaryAsync(CancellationToken ct = default)
        {
            return new DemoSummary(
                Usuarios: await _context.Usuario.AsNoTracking().CountAsync(ct),
                Empleados: await _context.Empleado.AsNoTracking().CountAsync(ct),
                Clientes: await _context.Cliente.AsNoTracking().CountAsync(ct),
                Vehiculos: await _context.Vehiculo.AsNoTracking().CountAsync(ct),
                Proveedores: await _context.Proveedor.AsNoTracking().CountAsync(ct),
                Repuestos: await _context.Repuesto.AsNoTracking().CountAsync(ct),
                Herramientas: await _context.Herramienta.AsNoTracking().CountAsync(ct),
                ImagenesHerramienta: await _context.ImagenHerramienta.AsNoTracking().CountAsync(ct),
                OrdenesTrabajo: await _context.OrdenTrabajo.AsNoTracking().CountAsync(ct),
                OtRepuestos: await _context.OtRepuesto.AsNoTracking().CountAsync(ct),
                OtHerramientas: await _context.OtHerramienta.AsNoTracking().CountAsync(ct),
                PedidosRepuesto: await _context.PedidoRepuesto.AsNoTracking().CountAsync(ct),
                DetallesPedidoRepuesto: await _context.DetallePedidoRepuesto.AsNoTracking().CountAsync(ct),
                ExecutedAt: DateTimeOffset.UtcNow,
                ExecutedBy: null);
        }

        public async Task<DemoSummary> SeedAsync(string? executedBy = null, CancellationToken ct = default)
        {
            EnsureAllowedEnvironment();

            // Idempotencia: si ya existen datos de dominio sembrados, no duplicar
            if (await _context.Cliente.AsNoTracking().AnyAsync(ct) ||
                await _context.OrdenTrabajo.AsNoTracking().AnyAsync(ct))
            {
                var existing = await GetCurrentSummaryAsync(ct);
                _logger.LogInformation(
                    "SeedAsync omitido (idempotente): la base ya contiene datos de demo. Ejecutado por {User} a las {Timestamp}",
                    executedBy ?? "sistema", DateTimeOffset.UtcNow);
                return existing with { ExecutedBy = executedBy };
            }

            var today = DateTime.Today;

            await using var tx = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                // 1. USUARIOS (22) — conserva SeedAdmin y SeedEmpleado + segundo mecánico + adicionales
                var adminEmail = _config["SeedAdmin:Email"] ?? "admin@taller.com";
                var adminPassword = _config["SeedAdmin:Password"] ?? "Admin123!";
                var empEmail = _config["SeedEmpleado:Email"] ?? "empleado@taller.com";
                var empPassword = _config["SeedEmpleado:Password"] ?? "Mec123!";

                var usuarios = new List<Usuario>(22);

                var uAdmin = CreateUsuario(adminEmail, adminPassword, "Administrador", today.AddDays(-60));
                var uEmp1 = CreateUsuario(empEmail, empPassword, "Empleado", today.AddDays(-58));
                var uEmp2 = CreateUsuario("mecanico2@taller.com", empPassword, "Empleado", today.AddDays(-55));
                usuarios.Add(uAdmin);
                usuarios.Add(uEmp1);
                usuarios.Add(uEmp2);

                for (int i = 4; i <= 22; i++)
                {
                    usuarios.Add(CreateUsuario(
                        $"operador{i:00}@taller.com",
                        empPassword,
                        "Empleado",
                        today.AddDays(-50 + i)));
                }

                _context.Usuario.AddRange(usuarios);
                await _context.SaveChangesAsync(ct);

                // 2. EMPLEADOS (22) — Id 1 = Admin, Id 2 = Empleado principal, Id 3 = Segundo empleado, 4..22 sin usuario
                var nombresEmpleados = new (string Nombre, string Apellido, string Dni, string Tel)[]
                {
                    ("Martín", "Becerra", "30111222", "2664100001"),
                    ("Lucas", "Aguilera", "32222333", "2664100002"),
                    ("Diego", "Fernández", "33333444", "2664100003"),
                    ("Matías", "Sosa", "34100004", "2664100004"),
                    ("Facundo", "Pereyra", "34100005", "2664100005"),
                    ("Nicolás", "Gómez", "34100006", "2664100006"),
                    ("Gonzalo", "Rojas", "34100007", "2664100007"),
                    ("Sebastián", "Molina", "34100008", "2664100008"),
                    ("Ezequiel", "Vega", "34100009", "2664100009"),
                    ("Cristian", "Suárez", "34100010", "2664100010"),
                    ("Hernán", "Quiroga", "34100011", "2664100011"),
                    ("Leandro", "Paz", "34100012", "2664100012"),
                    ("Federico", "Navarro", "34100013", "2664100013"),
                    ("Ramiro", "Castillo", "34100014", "2664100014"),
                    ("Ignacio", "Herrera", "34100015", "2664100015"),
                    ("Pablo", "Acosta", "34100016", "2664100016"),
                    ("Bruno", "Medina", "34100017", "2664100017"),
                    ("Tomás", "Silva", "34100018", "2664100018"),
                    ("Agustín", "Castro", "34100019", "2664100019"),
                    ("Emiliano", "Ortiz", "34100020", "2664100020"),
                    ("Maximiliano", "Benítez", "34100021", "2664100021"),
                    ("Esteban", "Romero", "34100022", "2664100022")
                };

                var empleados = new List<Empleado>(22);
                for (int i = 0; i < nombresEmpleados.Length; i++)
                {
                    int? usuarioId = i switch
                    {
                        0 => uAdmin.id,
                        1 => uEmp1.id,
                        2 => uEmp2.id,
                        _ => null
                    };

                    empleados.Add(new Empleado
                    {
                        Nombre = nombresEmpleados[i].Nombre,
                        Apellido = nombresEmpleados[i].Apellido,
                        Dni = nombresEmpleados[i].Dni,
                        Telefono = nombresEmpleados[i].Tel,
                        UsuarioId = usuarioId,
                        Created_at = today.AddDays(-50 + i),
                        Updated_at = today.AddDays(-50 + i)
                    });
                }

                _context.Empleado.AddRange(empleados);
                await _context.SaveChangesAsync(ct);

                var empAdmin = empleados[0];
                var empPrincipal = empleados[1];
                var empSecundario = empleados[2];

                // 3. CLIENTES (24)
                var datosClientes = new (string Nombre, string Apellido)[]
                {
                    ("Carlos", "Mendoza"), ("Laura", "Giménez"), ("Jorge", "Álvarez"), ("María", "Domínguez"),
                    ("Roberto", "Funes"), ("Ana", "Morales"), ("Gustavo", "Peralta"), ("Valeria", "Cabrera"),
                    ("Daniel", "Lucero"), ("Sofía", "Bustos"), ("Fernando", "Correa"), ("Paula", "Ríos"),
                    ("Alejandro", "Miranda"), ("Carolina", "Vargas"), ("Miguel", "Arias"), ("Lucía", "Ojeda"),
                    ("Ricardo", "Sánchez"), ("Gabriela", "Ponce"), ("Eduardo", "Ledesma"), ("Romina", "Toledo"),
                    ("Sergio", "Gutiérrez"), ("Florencia", "Escobar"), ("Héctor", "Flores"), ("Verónica", "Salinas")
                };

                var clientes = new List<Cliente>(24);
                for (int i = 0; i < datosClientes.Length; i++)
                {
                    int n = i + 1;
                    clientes.Add(new Cliente
                    {
                        Nombre = datosClientes[i].Nombre,
                        Apellido = datosClientes[i].Apellido,
                        Dni = $"{27100000 + n}",
                        Telefono = $"26642000{n:00}",
                        Email = $"cliente{n:00}@demo.local",
                        Created_at = today.AddDays(-45 + i),
                        Updated_at = today.AddDays(-45 + i)
                    });
                }

                _context.Cliente.AddRange(clientes);
                await _context.SaveChangesAsync(ct);

                // 4. PROVEEDORES (6)
                var proveedores = new List<Proveedor>
                {
                    new() { Nombre = "Autopartes San Luis S.R.L.", Contacto = "Horacio Díaz", Telefono = "2664301001", CondicionesCompra = "Cuenta corriente 30 días", Created_at = today.AddDays(-60), Updated_at = today.AddDays(-60) },
                    new() { Nombre = "Distribuidora Cuyo Repuestos", Contacto = "Mónica Paredes", Telefono = "2664301002", CondicionesCompra = "Transferencia 10% dto.", Created_at = today.AddDays(-58), Updated_at = today.AddDays(-58) },
                    new() { Nombre = "Frenos y Embragues del Centro", Contacto = "Oscar Ibáñez", Telefono = "2664301003", CondicionesCompra = "Cheque 30/60 días", Created_at = today.AddDays(-56), Updated_at = today.AddDays(-56) },
                    new() { Nombre = "Lubricentro Mayorista Puntano", Contacto = "Silvia Roldán", Telefono = "2664301004", CondicionesCompra = "Contado contra entrega", Created_at = today.AddDays(-54), Updated_at = today.AddDays(-54) },
                    new() { Nombre = "Encendido y Baterías Oeste", Contacto = "Raúl Godoy", Telefono = "2664301005", CondicionesCompra = "Cuenta corriente 15 días", Created_at = today.AddDays(-52), Updated_at = today.AddDays(-52) },
                    new() { Nombre = "Rodamientos y Correas Sur", Contacto = "Patricia Bravo", Telefono = "2664301006", CondicionesCompra = "Transferencia bancaria", Created_at = today.AddDays(-50), Updated_at = today.AddDays(-50) }
                };

                _context.Proveedor.AddRange(proveedores);
                await _context.SaveChangesAsync(ct);

                // 5. VEHÍCULOS (25) — patentes argentinas únicas
                var datosVehiculos = new (string Patente, string Marca, string Modelo, int Anio, TipoVehiculo Tipo, int ClienteIdx, string Obs)[]
                {
                    ("AB123CD", "Toyota", "Corolla", 2019, TipoVehiculo.Auto, 0, "Service cada 10.000 km"),
                    ("AC234DE", "Volkswagen", "Gol Trend", 2018, TipoVehiculo.Auto, 0, "Segundo vehículo del cliente"),
                    ("AD345EF", "Ford", "Ranger", 2021, TipoVehiculo.Camioneta, 1, "Uso rural, revisar suspensión"),
                    ("AE456FG", "Chevrolet", "Onix", 2022, TipoVehiculo.Auto, 2, "Motor 1.2 turbo"),
                    ("AF567GH", "Peugeot", "208", 2023, TipoVehiculo.Auto, 3, "En garantía de pintura"),
                    ("AB678HI", "Fiat", "Cronos", 2021, TipoVehiculo.Auto, 4, "GNC 5ta generación"),
                    ("AC789IJ", "Renault", "Kangoo", 2020, TipoVehiculo.Camioneta, 5, "Vehículo de reparto"),
                    ("AD890JK", "Honda", "Wave 110", 2022, TipoVehiculo.Moto, 6, "Cambio de transmisión reciente"),
                    ("AE901KL", "Toyota", "Hilux", 2020, TipoVehiculo.Camioneta, 7, "4x4 SRX"),
                    ("AF012LM", "Volkswagen", "Amarok", 2019, TipoVehiculo.Camioneta, 8, "V6 automática"),
                    ("AB112MN", "Ford", "Fiesta", 2017, TipoVehiculo.Auto, 9, "Titanium 1.6"),
                    ("AC223NO", "Chevrolet", "Cruze", 2021, TipoVehiculo.Auto, 10, "Sedán 1.4T"),
                    ("AD334OP", "Renault", "Sandero", 2018, TipoVehiculo.Auto, 11, "Stepway"),
                    ("AE445PQ", "Fiat", "Toro", 2022, TipoVehiculo.Camioneta, 12, "Volcano diesel"),
                    ("AF556QR", "Peugeot", "Partner", 2019, TipoVehiculo.Camioneta, 13, "Furgón 1.6 HDI"),
                    ("AB667RS", "Yamaha", "FZ 25", 2021, TipoVehiculo.Moto, 14, "Service completo"),
                    ("AC778ST", "Nissan", "Frontier", 2022, TipoVehiculo.Camioneta, 15, "Cabina doble"),
                    ("AD889TU", "Citroen", "C3", 2018, TipoVehiculo.Auto, 16, "Nafta 1.5"),
                    ("AE990UV", "Honda", "HR-V", 2020, TipoVehiculo.Camioneta, 17, "CVT"),
                    ("AF101VW", "Toyota", "Etios", 2019, TipoVehiculo.Auto, 18, "Hatchback XLS"),
                    ("AB202WX", "Volkswagen", "Polo", 2023, TipoVehiculo.Auto, 19, "MSI"),
                    ("AC303XY", "Ford", "EcoSport", 2018, TipoVehiculo.Camioneta, 20, "1.5 Dragon"),
                    ("AD404YZ", "Chevrolet", "S10", 2020, TipoVehiculo.Camioneta, 21, "High Country"),
                    ("AE505ZA", "Renault", "Logan", 2017, TipoVehiculo.Auto, 22, "Taxi habilitado"),
                    ("AF606AB", "Bajaj", "Rouser NS200", 2023, TipoVehiculo.Moto, 23, "Control de válvulas")
                };

                var vehiculos = new List<Vehiculo>(25);
                for (int i = 0; i < datosVehiculos.Length; i++)
                {
                    var v = datosVehiculos[i];
                    vehiculos.Add(new Vehiculo
                    {
                        patente = v.Patente,
                        marca = v.Marca,
                        modelo = v.Modelo,
                        anio = v.Anio,
                        tipo = v.Tipo,
                        observaciones = v.Obs,
                        clienteId = clientes[v.ClienteIdx].Id,
                        created_at = today.AddDays(-40 + i),
                        updated_at = today.AddDays(-40 + i)
                    });
                }

                _context.Vehiculo.AddRange(vehiculos);
                await _context.SaveChangesAsync(ct);

                // 6. HERRAMIENTAS (22) — 14 Disponible, 5 EnUso (índices 14..18), 3 EnMantenimiento (índices 19..21)
                var datosHerramientas = new (string Cod, string Nombre, EstadoHerramienta Estado, string Ubic)[]
                {
                    ("HER-001", "Llave dinamométrica 1/2\"", EstadoHerramienta.Disponible, "Tablero A1"),
                    ("HER-002", "Escáner OBD-II Multimarca", EstadoHerramienta.Disponible, "Armario Electrónica"),
                    ("HER-003", "Gato hidráulico 3 toneladas", EstadoHerramienta.Disponible, "Fosa 1"),
                    ("HER-004", "Juego de tubos milimétricos 46 pzas", EstadoHerramienta.Disponible, "Carro 1"),
                    ("HER-005", "Compresímetro nafta/diesel", EstadoHerramienta.Disponible, "Tablero B2"),
                    ("HER-006", "Multímetro digital Fluke", EstadoHerramienta.Disponible, "Armario Electrónica"),
                    ("HER-007", "Pistola neumática de impacto 1/2\"", EstadoHerramienta.Disponible, "Banco Neumático"),
                    ("HER-008", "Extractor de rodamientos 3 patas", EstadoHerramienta.Disponible, "Tablero C1"),
                    ("HER-009", "Prensa espirales de suspensión", EstadoHerramienta.Disponible, "Zona Tren Delantero"),
                    ("HER-010", "Cargador arrancador de baterías", EstadoHerramienta.Disponible, "Pared Sur"),
                    ("HER-011", "Calibre digital acero inox", EstadoHerramienta.Disponible, "Cajón Precisión"),
                    ("HER-012", "Lámpara estroboscópica puesta a punto", EstadoHerramienta.Disponible, "Tablero A3"),
                    ("HER-013", "Purgador de frenos neumático", EstadoHerramienta.Disponible, "Zona Frenos"),
                    ("HER-014", "Taladro percutor inalámbrico 20V", EstadoHerramienta.Disponible, "Carro 2"),
                    ("HER-015", "Llave de impacto inalámbrica 18V", EstadoHerramienta.EnUso, "Elevador 1"),
                    ("HER-016", "Escáner osciloscopio automotriz", EstadoHerramienta.EnUso, "Elevador 2"),
                    ("HER-017", "Torquímetro de precisión 3/8\"", EstadoHerramienta.EnUso, "Banco Motor"),
                    ("HER-018", "Extractor de inyectores common rail", EstadoHerramienta.EnUso, "Elevador 3"),
                    ("HER-019", "Alineador láser de faros", EstadoHerramienta.EnUso, "Box Diagnóstico"),
                    ("HER-020", "Compresor de aire 200L", EstadoHerramienta.EnMantenimiento, "Sala Compresor"),
                    ("HER-021", "Elevador hidráulico 2 columnas #2", EstadoHerramienta.EnMantenimiento, "Nave Central"),
                    ("HER-022", "Balanceadora digital de neumáticos", EstadoHerramienta.EnMantenimiento, "Gomería")
                };

                var herramientas = new List<Herramienta>(22);
                for (int i = 0; i < datosHerramientas.Length; i++)
                {
                    var h = datosHerramientas[i];
                    herramientas.Add(new Herramienta
                    {
                        Codigo = h.Cod,
                        Nombre = h.Nombre,
                        Estado = h.Estado,
                        Ubicacion = h.Ubic,
                        Created_at = today.AddDays(-50 + i),
                        Updated_at = today.AddDays(-10)
                    });
                }

                _context.Herramienta.AddRange(herramientas);
                await _context.SaveChangesAsync(ct);

                // 7. IMÁGENES DE HERRAMIENTAS (4 archivos PNG reales en wwwroot/uploads/herramienta/)
                var demoImages = new (int HerrIdx, string FileName, byte[] Bytes)[]
                {
                    (0, "demo-her-001.png", PngBlue),
                    (1, "demo-her-002.png", PngGreen),
                    (14, "demo-her-015.png", PngAmber),
                    (19, "demo-her-020.png", PngSlate)
                };

                var imagenes = new List<ImagenHerramienta>(4);
                var dirHerr = Path.Combine(GetWebRootPathSafe(), "uploads", "herramienta");
                Directory.CreateDirectory(dirHerr);

                foreach (var img in demoImages)
                {
                    var fullPath = Path.Combine(dirHerr, img.FileName);
                    await File.WriteAllBytesAsync(fullPath, img.Bytes, ct);
                    imagenes.Add(new ImagenHerramienta
                    {
                        HerramientaId = herramientas[img.HerrIdx].Id,
                        Url = "/uploads/herramienta/" + img.FileName
                    });
                }

                _context.ImagenHerramienta.AddRange(imagenes);
                await _context.SaveChangesAsync(ct);

                // 8. REPUESTOS (28) — 6 con stock crítico (<= stockMinimo y stockMinimo > 0), 5 con stock <= 5, 1 sin proveedor
                var datosRepuestos = new (string Cod, string Desc, decimal Precio, int Stock, int Min, int? ProvIdx)[]
                {
                    ("REP-001", "Filtro de aceite Toyota Corolla", 12500.00m, 2, 5, 0),       // Crítico & <=5
                    ("REP-002", "Pastillas de freno delanteras VW Gol", 34900.50m, 3, 6, 2),  // Crítico & <=5
                    ("REP-003", "Bujía de encendido NGK Iridium", 18200.00m, 4, 8, 4),        // Crítico & <=5
                    ("REP-004", "Correa de distribución Gates 1.6", 46500.00m, 1, 4, 5),      // Crítico & <=5
                    ("REP-005", "Aceite sintético 5W-30 4L", 52800.00m, 5, 8, 3),             // Crítico & <=5
                    ("REP-006", "Batería 12x65 Moura", 148900.00m, 6, 6, 4),                  // Crítico (== min)
                    ("REP-007", "Filtro de aire Peugeot 208", 16400.00m, 22, 5, 0),
                    ("REP-008", "Filtro de habitáculo carbón activo", 14200.00m, 18, 4, 0),
                    ("REP-009", "Filtro de combustible diesel Hilux", 29500.00m, 15, 4, 1),
                    ("REP-010", "Disco de freno ventilado par", 78500.00m, 12, 4, 2),
                    ("REP-011", "Kit de embrague completo 1.6", 185000.00m, 8, 2, 2),
                    ("REP-012", "Amortiguador delantero Monroe", 67400.00m, 14, 4, 1),
                    ("REP-013", "Bieleta barra estabilizadora", 15800.00m, 26, 6, 1),
                    ("REP-014", "Extremo de dirección reforzado", 21300.00m, 20, 5, 1),
                    ("REP-015", "Líquido de frenos DOT 4 500ml", 8900.00m, 35, 10, 3),
                    ("REP-016", "Refrigerante orgánico concentrado 1L", 11500.00m, 40, 10, 3),
                    ("REP-017", "Bomba de agua aluminio", 54200.00m, 10, 3, 5),
                    ("REP-018", "Tensor de correa poly-V", 31800.00m, 12, 3, 5),
                    ("REP-019", "Rulemán de rueda delantero SKF", 38400.00m, 16, 4, 5),
                    ("REP-020", "Bobina de encendido lápiz", 42900.00m, 11, 3, 4),
                    ("REP-021", "Sensor de oxígeno sonda lambda", 64500.00m, 9, 2, 4),
                    ("REP-022", "Lámpara H7 halógena Osram", 7600.00m, 45, 10, 4),
                    ("REP-023", "Escobillas limpiaparabrisas par", 24500.00m, 19, 5, 0),
                    ("REP-024", "Junta tapa de válvulas silicona", 19800.00m, 14, 3, 0),
                    ("REP-025", "Termostato con cuerpo plástico", 36700.00m, 10, 3, 1),
                    ("REP-026", "Aceite de caja 75W-90 1L", 22400.00m, 24, 6, 3),
                    ("REP-027", "Cable de embrague reforzado", 17900.00m, 15, 4, 2),
                    ("REP-028", "Abrazadera metálica surtida (sin proveedor)", 3500.00m, 30, 5, null) // Sin proveedor
                };

                var repuestos = new List<Repuesto>(28);
                for (int i = 0; i < datosRepuestos.Length; i++)
                {
                    var r = datosRepuestos[i];
                    repuestos.Add(new Repuesto
                    {
                        codigo = r.Cod,
                        descripcion = r.Desc,
                        precioUnitario = r.Precio,
                        cantidadStock = r.Stock,
                        stockMinimo = r.Min,
                        proveedorId = r.ProvIdx.HasValue ? proveedores[r.ProvIdx.Value].Id : null,
                        created_at = today.AddDays(-35 + i),
                        updated_at = today.AddDays(-5)
                    });
                }

                _context.Repuesto.AddRange(repuestos);
                await _context.SaveChangesAsync(ct);

                // 9. ÓRDENES DE TRABAJO (22) — 12 de Empleado #2 (Lucas), 10 de Empleado #3 (Diego), en los 4 estados
                var datosOts = new (int VehIdx, int EmpIdx, EstadoOrden Estado, int DiasAtras, decimal Horas, string Falla)[]
                {
                    // Empleado #2 (Lucas Aguilera) — 12 OTs (5 EnReparacion, 3 Pendiente, 2 Finalizada, 2 Entregada)
                    (0, 1, EstadoOrden.EnReparacion, 2, 3.50m, "Service 60.000 km: cambio de aceite, filtros y control de frenos"),
                    (2, 1, EstadoOrden.EnReparacion, 3, 4.00m, "Ruido en tren delantero derecho y alineación"),
                    (4, 1, EstadoOrden.EnReparacion, 4, 2.50m, "Falla intermitente de encendido en cilindro 2"),
                    (6, 1, EstadoOrden.EnReparacion, 5, 5.00m, "Cambio de kit de distribución y bomba de agua"),
                    (8, 1, EstadoOrden.EnReparacion, 1, 3.00m, "Pérdida de refrigerante en carcasa de termostato"),
                    (10, 1, EstadoOrden.Pendiente, 0, 2.00m, "Revisión de batería y alternador, cuesta arrancar en frío"),
                    (12, 1, EstadoOrden.Pendiente, 1, 1.50m, "Cambio de pastillas delanteras y purgado de frenos"),
                    (14, 1, EstadoOrden.Pendiente, 2, 2.50m, "Diagnóstico testigo Check Engine encendido"),
                    (16, 1, EstadoOrden.Finalizada, 8, 4.50m, "Reemplazo de embrague completo y cable"),
                    (18, 1, EstadoOrden.Finalizada, 10, 2.00m, "Service anual completo con cambio de bujías"),
                    (20, 1, EstadoOrden.Entregada, 18, 3.00m, "Cambio de amortiguadores delanteros y bieletas"),
                    (22, 1, EstadoOrden.Entregada, 22, 1.50m, "Regulación de válvulas y cambio de aceite"),

                    // Empleado #3 (Diego Fernández) — 10 OTs (3 EnReparacion, 2 Pendiente, 2 Finalizada, 3 Entregada)
                    (1, 2, EstadoOrden.EnReparacion, 2, 3.00m, "Vibración al frenar en ruta: rectificado/cambio de discos"),
                    (3, 2, EstadoOrden.EnReparacion, 4, 4.00m, "Diagnóstico inyección electrónica y sonda lambda"),
                    (5, 2, EstadoOrden.EnReparacion, 6, 2.50m, "Zumbido en rueda delantera izquierda: rulemán"),
                    (7, 2, EstadoOrden.Pendiente, 0, 1.50m, "Service de moto 15.000 km y tensado de cadena"),
                    (9, 2, EstadoOrden.Pendiente, 3, 3.50m, "Control de caja automática y cambio de fluido"),
                    (11, 2, EstadoOrden.Finalizada, 9, 2.50m, "Cambio de bobina de encendido y escaneo"),
                    (13, 2, EstadoOrden.Finalizada, 12, 4.00m, "Mantenimiento tren delantero y extremos de dirección"),
                    (15, 2, EstadoOrden.Entregada, 15, 1.50m, "Cambio de filtro de aire y aceite sintético"),
                    (17, 2, EstadoOrden.Entregada, 20, 2.00m, "Reemplazo de junta de tapa de válvulas"),
                    (19, 2, EstadoOrden.Entregada, 25, 2.00m, "Cambio de lámparas delanteras y escobillas")
                };

                var ots = new List<OrdenTrabajo>(22);
                foreach (var o in datosOts)
                {
                    var ingreso = today.AddDays(-o.DiasAtras);
                    ots.Add(new OrdenTrabajo
                    {
                        VehiculoId = vehiculos[o.VehIdx].id,
                        EmpleadoId = empleados[o.EmpIdx].Id,
                        Estado = o.Estado,
                        FechaIngreso = ingreso,
                        FechaEstimadaEntrega = ingreso.AddDays(3),
                        HorasEstimadas = o.Horas,
                        DescripcionFalla = o.Falla,
                        Created_at = ingreso,
                        Updated_at = ingreso
                    });
                }

                _context.OrdenTrabajo.AddRange(ots);
                await _context.SaveChangesAsync(ct);

                // 10. USOS DE REPUESTO EN OT (24) — pares únicos (ot_id, repuesto_id), empleado coherente con OT
                var datosOtRepuestos = new (int OtIdx, int RepIdx, int Cant)[]
                {
                    (0, 0, 1), (0, 4, 1), (0, 6, 1),
                    (1, 12, 2), (1, 13, 2),
                    (2, 2, 4), (2, 19, 1),
                    (3, 3, 1), (3, 16, 1), (3, 17, 1),
                    (4, 24, 1), (4, 15, 2),
                    (8, 10, 1), (8, 26, 1),
                    (9, 0, 1), (9, 2, 4),
                    (10, 11, 2), (10, 12, 2),
                    (12, 9, 1), (12, 1, 1),
                    (13, 20, 1),
                    (14, 18, 1),
                    (17, 19, 1),
                    (20, 23, 1)
                };

                var otRepuestos = datosOtRepuestos.Select(x => new OtRepuesto
                {
                    ot_id = ots[x.OtIdx].Id,
                    repuesto_id = repuestos[x.RepIdx].id,
                    empleado_id = ots[x.OtIdx].EmpleadoId,
                    cantidad_usada = x.Cant
                }).ToList();

                _context.OtRepuesto.AddRange(otRepuestos);
                await _context.SaveChangesAsync(ct);

                // 11. PRÉSTAMOS DE HERRAMIENTAS (22)
                // Regla 4.3: las 5 herramientas EnUso (índices 14..18) tienen exactamente 1 préstamo abierto cada una;
                // las demás (0..13 y 19..21) NO tienen ningún préstamo abierto (solo préstamos ya devueltos).
                var otHerramientas = new List<OtHerramienta>(22)
                {
                    // 5 préstamos ABIERTOS (fecha_devolucion == null) -> 1:1 con HER-015..HER-019
                    new() { ot_id = ots[0].Id, herramienta_id = herramientas[14].Id, empleado_id = empPrincipal.Id, fecha_prestamo = today.AddDays(-1), fecha_devolucion = null },
                    new() { ot_id = ots[2].Id, herramienta_id = herramientas[15].Id, empleado_id = empPrincipal.Id, fecha_prestamo = today.AddDays(-2), fecha_devolucion = null },
                    new() { ot_id = ots[3].Id, herramienta_id = herramientas[16].Id, empleado_id = empPrincipal.Id, fecha_prestamo = today.AddDays(-1), fecha_devolucion = null },
                    new() { ot_id = ots[12].Id, herramienta_id = herramientas[17].Id, empleado_id = empSecundario.Id, fecha_prestamo = today.AddDays(-2), fecha_devolucion = null },
                    new() { ot_id = ots[13].Id, herramienta_id = herramientas[18].Id, empleado_id = empSecundario.Id, fecha_prestamo = today.AddDays(-1), fecha_devolucion = null }
                };

                // 17 préstamos DEVUELTOS (fecha_devolucion != null) sobre herramientas Disponible (0..13)
                for (int i = 0; i < 17; i++)
                {
                    int herrIdx = i % 14;
                    int otIdx = (i + 5) % ots.Count;
                    var inicio = today.AddDays(-24 + i);
                    otHerramientas.Add(new OtHerramienta
                    {
                        ot_id = ots[otIdx].Id,
                        herramienta_id = herramientas[herrIdx].Id,
                        empleado_id = ots[otIdx].EmpleadoId,
                        fecha_prestamo = inicio,
                        fecha_devolucion = inicio.AddHours(6)
                    });
                }

                _context.OtHerramienta.AddRange(otHerramientas);
                await _context.SaveChangesAsync(ct);

                // 12. PEDIDOS DE REPUESTOS (22) — 8 Pendiente, 10 Recibido, 4 Cancelado
                var pedidos = new List<PedidoRepuesto>(22);
                for (int i = 0; i < 22; i++)
                {
                    var estadoPedido = i switch
                    {
                        < 8 => EstadoPedido.Pendiente,
                        < 18 => EstadoPedido.Recibido,
                        _ => EstadoPedido.Cancelado
                    };
                    var fecha = today.AddDays(-28 + i);
                    pedidos.Add(new PedidoRepuesto
                    {
                        ProveedorId = proveedores[i % proveedores.Count].Id,
                        EmpleadoId = i % 2 == 0 ? empAdmin.Id : empPrincipal.Id,
                        Estado = estadoPedido,
                        Fecha = fecha,
                        Created_at = fecha,
                        Updated_at = fecha
                    });
                }

                _context.PedidoRepuesto.AddRange(pedidos);
                await _context.SaveChangesAsync(ct);

                // 13. DETALLES DE PEDIDO (clave compuesta pedido_id + repuesto_id)
                // Regla 4.3: pedidos Recibido tienen cantidad_recibida == cantidad_solicitada
                var detalles = new List<DetallePedidoRepuesto>();
                for (int i = 0; i < pedidos.Count; i++)
                {
                    var pedido = pedidos[i];
                    int rep1 = i % 27; // repuestos con proveedor (0..26)
                    int rep2 = (i + 5) % 27;
                    if (rep2 == rep1) rep2 = (rep1 + 1) % 27;

                    int cant1 = 5 + (i % 6);
                    int cant2 = 3 + (i % 4);
                    int rec1 = pedido.Estado == EstadoPedido.Recibido ? cant1 : 0;
                    int rec2 = pedido.Estado == EstadoPedido.Recibido ? cant2 : 0;

                    detalles.Add(new DetallePedidoRepuesto
                    {
                        pedido_id = pedido.Id,
                        repuesto_id = repuestos[rep1].id,
                        cantidad_solicitada = cant1,
                        cantidad_recibida = rec1
                    });

                    // Los primeros 10 pedidos llevan 2 renglones (incluye Pedido #1 Pendiente para la demo)
                    if (i < 10)
                    {
                        detalles.Add(new DetallePedidoRepuesto
                        {
                            pedido_id = pedido.Id,
                            repuesto_id = repuestos[rep2].id,
                            cantidad_solicitada = cant2,
                            cantidad_recibida = rec2
                        });
                    }
                }

                _context.DetallePedidoRepuesto.AddRange(detalles);
                await _context.SaveChangesAsync(ct);

                await tx.CommitAsync(ct);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }

            var summary = (await GetCurrentSummaryAsync(ct)) with { ExecutedBy = executedBy };
            _logger.LogInformation(
                "Datos de demo sembrados correctamente por {User} a las {Timestamp}: {Clientes} clientes, {Vehiculos} vehículos, {Ots} OTs, {Repuestos} repuestos.",
                executedBy ?? "sistema", summary.ExecutedAt, summary.Clientes, summary.Vehiculos, summary.OrdenesTrabajo, summary.Repuestos);

            return summary;
        }

        public async Task<DemoSummary> ResetAsync(string? executedBy = null, CancellationToken ct = default)
        {
            EnsureAllowedEnvironment();

            _logger.LogWarning(
                "Iniciando reseteo completo de datos de demo solicitado por {User} a las {Timestamp}.",
                executedBy ?? "sistema", DateTimeOffset.UtcNow);

            // Paso 1: Borrado de todas las tablas en orden seguro (hijos -> padres) dentro de transacción
            var isMySql = (_context.Database.ProviderName ?? string.Empty)
                .Contains("MySql", StringComparison.OrdinalIgnoreCase);

            await using (var tx = await _context.Database.BeginTransactionAsync(ct))
            {
                try
                {
                    if (isMySql)
                    {
                        // MariaDB 10.4 rechaza el alias que genera ExecuteDeleteAsync (DELETE FROM `t` AS `o`)
                        foreach (var sql in DeleteOrderSql)
                        {
                            await _context.Database.ExecuteSqlRawAsync(sql, ct);
                        }
                    }
                    else
                    {
                        await _context.OtRepuesto.ExecuteDeleteAsync(ct);
                        await _context.OtHerramienta.ExecuteDeleteAsync(ct);
                        await _context.DetallePedidoRepuesto.ExecuteDeleteAsync(ct);
                        await _context.ImagenHerramienta.ExecuteDeleteAsync(ct);
                        await _context.OrdenTrabajo.ExecuteDeleteAsync(ct);
                        await _context.PedidoRepuesto.ExecuteDeleteAsync(ct);
                        await _context.Repuesto.ExecuteDeleteAsync(ct);
                        await _context.Vehiculo.ExecuteDeleteAsync(ct);
                        await _context.Herramienta.ExecuteDeleteAsync(ct);
                        await _context.Empleado.ExecuteDeleteAsync(ct);
                        await _context.Usuario.ExecuteDeleteAsync(ct);
                        await _context.Cliente.ExecuteDeleteAsync(ct);
                        await _context.Proveedor.ExecuteDeleteAsync(ct);
                    }

                    await tx.CommitAsync(ct);
                }
                catch
                {
                    await tx.RollbackAsync(ct);
                    throw;
                }
            }

            // Limpiar ChangeTracker tras ExecuteDeleteAsync
            _context.ChangeTracker.Clear();

            // Paso 2: Reiniciar AUTO_INCREMENT fuera de la transacción de borrado (MySQL hace commit implícito en DDL)
            await ResetAutoIncrementAsync(ct);

            // Paso 3: Limpiar archivos físicos huérfanos (herramientas y avatares salvo default.jpg)
            CleanUploadedFiles();

            // Paso 4: Volver a sembrar
            var summary = await SeedAsync(executedBy, ct);

            _logger.LogInformation(
                "Reseteo de demo finalizado con éxito por {User} a las {Timestamp}.",
                executedBy ?? "sistema", summary.ExecutedAt);

            return summary;
        }

        private void EnsureAllowedEnvironment()
        {
            if (!IsDemoModeEnabled)
                throw new InvalidOperationException("El modo demo está deshabilitado (DemoMode:Enabled = false).");

            var provider = _context.Database.ProviderName ?? string.Empty;
            if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
                return; // Pruebas unitarias en memoria

            var cs = _context.Database.GetConnectionString() ?? string.Empty;
            var builder = new DbConnectionStringBuilder { ConnectionString = cs };

            string? host = null;
            foreach (var key in new[] { "Server", "Host", "Data Source" })
            {
                if (builder.TryGetValue(key, out var val) && val != null)
                {
                    host = val.ToString()?.Trim();
                    break;
                }
            }

            bool isLocal = string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase);

            if (!isLocal)
            {
                throw new InvalidOperationException(
                    $"Reseteo bloqueado por seguridad: el host de base de datos '{host ?? "(desconocido)"}' no es local (solo se permite localhost o 127.0.0.1).");
            }
        }

        private async Task ResetAutoIncrementAsync(CancellationToken ct)
        {
            var provider = _context.Database.ProviderName ?? string.Empty;

            if (provider.Contains("MySql", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var sql in ResetAutoIncrementSql)
                {
                    await _context.Database.ExecuteSqlRawAsync(sql, ct);
                }
            }
            else if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                // En SQLite, sqlite_sequence solo existe si alguna tabla declara AUTOINCREMENT explícito
                var conn = _context.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open)
                    await conn.OpenAsync(ct);

                await using var checkCmd = conn.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='sqlite_sequence';";
                var exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync(ct)) > 0;
                if (exists)
                {
                    await _context.Database.ExecuteSqlRawAsync("DELETE FROM sqlite_sequence;", ct);
                }
            }
        }

        private void CleanUploadedFiles()
        {
            var webRoot = GetWebRootPathSafe();

            var dirHerr = Path.Combine(webRoot, "uploads", "herramienta");
            if (Directory.Exists(dirHerr))
            {
                foreach (var file in Directory.GetFiles(dirHerr))
                {
                    try { File.Delete(file); }
                    catch (IOException ex) { _logger.LogWarning(ex, "No se pudo eliminar archivo de herramienta {File}", file); }
                }
            }

            var dirAvatars = Path.Combine(webRoot, "uploads", "avatars");
            if (Directory.Exists(dirAvatars))
            {
                foreach (var file in Directory.GetFiles(dirAvatars))
                {
                    if (string.Equals(Path.GetFileName(file), "default.jpg", StringComparison.OrdinalIgnoreCase))
                        continue;

                    try { File.Delete(file); }
                    catch (IOException ex) { _logger.LogWarning(ex, "No se pudo eliminar avatar {File}", file); }
                }
            }
        }

        private string GetWebRootPathSafe()
        {
            if (!string.IsNullOrWhiteSpace(_env.WebRootPath))
                return _env.WebRootPath;

            var fallback = Path.Combine(Path.GetTempPath(), "taller-demo-wwwroot");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        private Usuario CreateUsuario(string email, string plainPassword, string rol, DateTime fecha)
        {
            var user = new Usuario
            {
                email = email,
                rol = rol,
                avatar_path = "/uploads/avatars/default.jpg",
                created_at = fecha,
                updated_at = fecha
            };
            user.password_hash = _hasher.HashPassword(user, plainPassword);
            return user;
        }
    }
}
