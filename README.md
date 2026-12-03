# 🔧 Taller Becerra Aguilera — Sistema de Gestión para Talleres Mecánicos

![ASP.NET](https://img.shields.io/badge/Backend-ASP.NET%20Core%208%20MVC-512BD4?logo=dotnet)
![EF Core](https://img.shields.io/badge/ORM-EF%20Core%208%20%2F%20MariaDB-00758F?logo=mysql)
![Frontend](https://img.shields.io/badge/UI-Razor%20%2B%20Tailwind%20CSS%20Offline-38B2AC?logo=tailwindcss)
![Vue.js](https://img.shields.io/badge/SPA%20M%C3%B3dulo-Vue.js%203%20%2B%20Axios-4FC08D?logo=vue.js)
![SignalR](https://img.shields.io/badge/Tiempo%20Real-SignalR%20WebSockets-0EA5E9?logo=dotnet)
![Seguridad](https://img.shields.io/badge/Auth-Cookies%20%2B%20JWT%20Bearer-F59E0B?logo=jsonwebtokens)
![Tests](https://img.shields.io/badge/Tests-33%20xUnit%20%2B%2020%20Postman-16A34A?logo=dotnet)

Plataforma web integral desarrollada en **.NET 8** para centralizar la operación diaria y la administración comercial de un taller mecánico automotor: recepción de vehículos, seguimiento de órdenes de trabajo (OT) con notificaciones en tiempo real, control transaccional de inventario de repuestos, órdenes de compra a proveedores, préstamo de herramientas, reportes de facturación y API REST para integraciones externas. Funciona **100% offline** (sin CDNs externos).

---

## ✨ Características Principales

- **Gestión operativa punta a punta:** registro de clientes y vehículos, asignación de órdenes de trabajo a mecánicos, máquina de estados lineal (`Pendiente → En Reparación → Finalizada → Entregada`) y baja lógica (`Anulada`) preservando historial y auditoría.
- **Notificaciones en tiempo real (SignalR):** campanita flotante global en `_Layout.cshtml` para administradores con WebSockets (`/tallerHub`), toast emergente, contador de no leídas e historial de sesión (`sessionStorage`).
- **Inventario transaccional y atómico:** descuento de stock en SQL atómico (`UPDATE ... WHERE cantidad_stock >= @cantidad`) dentro de transacción ACID, alertas de stock crítico y recepción idempotente de pedidos a proveedores.
- **Control de pañol y archivos seguros:** galería fotográfica por herramienta y avatar de perfil validados por extensión, tamaño (`≤ 5 MB`) y **magic bytes** reales (`JPG/PNG/WEBP`), nombre `Guid` y limpieza física en disco.
- **Interfaz ágil 100% offline:** listados paginados en servidor SQL, selectores asíncronos remotos (Select2), módulo reactivo en Vue 3 + Axios sin recargas, reportes con Chart.js + exportación CSV UTF-8 y toggle accesible de contraseña en todos los campos `password`.
- **Seguridad multicapa y API externa:** cookies cifradas `HttpOnly`, hashing PBKDF2, `FallbackPolicy`, roles (`Administrador` / `Empleado`), protección Anti-IDOR y CSRF, Logout por `POST` y API REST independiente con JWT (`HS256`).

---

## 🏗️ Mapa de Requisitos y Arquitectura Técnica (R1–R7)

| Requisito / Capacidad | Implementación en el Proyecto |
| :--- | :--- |
| **R1 — Modelo de Datos Relacional (4+ tablas + 1:N)** | 13 entidades en `Models/` mapeadas en `Data/ApplicationDbContext.cs` (`Cliente 1:N Vehiculo`, `Vehiculo 1:N OrdenTrabajo`, `Empleado 1:N OrdenTrabajo`, `Proveedor 1:N Repuesto`, `Herramienta 1:N ImagenHerramienta`; relaciones `N:N` con datos propios en `DetallePedidoRepuesto` con clave primaria compuesta, `OtRepuesto` y `OtHerramienta`; integridad `DeleteBehavior.Restrict` en `PedidoRepuesto → Proveedor`). |
| **R2 — Seguridad, Login, Roles y Avatar** | `Program.cs` (`CookieAuthentication` + `FallbackPolicy`), `Controllers/UsuarioController.cs` (`PasswordHasher<Usuario>` PBKDF2, `Perfil`, `EditarAvatar`, `CambiarClave`), `Helpers/ClaimsPrincipalExtensions.cs` (`TryGetUserId`), Anti-IDOR (`403`), `[ValidateAntiForgeryToken]`, Logout por `POST` y avatar con validación por *magic bytes* en `wwwroot/uploads/avatars/`. |
| **R3 — Uso de Archivos (adicional al avatar)** | Galería de herramientas en `Controllers/ImagenHerramientaController.cs`, `Repositorios/ImagenHerramientaRepositorio.cs` y `Helpers/ImagenHelper.cs` (`JPG/PNG/WEBP` hasta `5 MB`, *magic bytes*, `Guid` en `wwwroot/uploads/herramienta/` y borrado físico sincronizado al eliminar imagen o herramienta). |
| **R4 — ABM/CRUD con Vue.js 3 + AJAX** | `Views/Proveedor/Index.cshtml` + `wwwroot/js/proveedores.js` (Vue 3 + Axios + filtro reactivo `computed` + cabecera `RequestVerificationToken`) conectado a `Controllers/ProveedorController.cs` (`GetAll`, `Add`, `Update`, `Delete`). |
| **R5 — Paginación Server-Side (SQL)** | `Helpers/PaginatedList.cs` (`CountAsync` + `Skip`/`Take` sobre `IQueryable<T>`), utilizado en `OrdenTrabajoController` (`Index` y `MisOTs`), `ClienteController`, `VehiculoController`, `EmpleadoController`, `RepuestoController`, `HerramientaController`, `PedidoRepuestoController`, `UsuarioController`, `OtHerramientaController` y `OtRepuestoController`. |
| **R6 — Buscadores Asíncronos (Select2 AJAX)** | Consultas remotas en SQL (`AsNoTracking` + `Take(20)` + debounce `250 ms` + precarga en `Edit`): `ClienteController.BuscarClientes`, `OrdenTrabajoController.BuscarVehiculos` y `BuscarEmpleados`, `PedidoRepuestoController.GetProveedores` y `GetEmpleados`, `DetallePedidoRepuestoController.GetRepuestos`, `RepuestoController.BuscarProveedores` y `UsuarioController.BuscarEmpleados`. |
| **R7 — API REST con JWT + Postman** | `Controllers/Api/AuthApiController.cs` (`POST /api/auth/login`) y `Controllers/Api/RepuestosApiController.cs` protegido con `JwtBearerDefaults.AuthenticationScheme`, DTO `CreateRepuestoRequest`, paginado obligatorio y colección `docs/TallerAPI.postman_collection.json` (`20` requests / `32` assertions). |
| **Tiempo Real (SignalR)** | `Hubs/TallerHub.cs` (Hub transitorio + grupo `Administradores`), emisión desde `OrdenTrabajoController.CambiarEstado` vía `IHubContext<TallerHub>` y campanita flotante global en `Views/Shared/_Layout.cshtml` + `wwwroot/js/dashboard-signalr.js`. |
| **Pruebas Automatizadas** | **33 tests xUnit** en `Tests/StockYPaginadoTests.cs` (28) y `Tests/DemoDataTests.cs` (5) sobre `Microsoft.EntityFrameworkCore.Sqlite` relacional in-memory (stock atómico, Anti-IDOR, máquina de estados, baja lógica, `RESTRICT`, *magic bytes*, borrado de imágenes/avatar, paginado y `/Demo`). |

---

## 🗂️ Estructura del Repositorio

```text
TallerBecerraAguilera/
├── Controllers/          # Controladores MVC y endpoints REST en Api/
├── Data/                 # ApplicationDbContext y DbInitializer (migraciones + seed idempotente)
├── Database/             # Script SQL inicial (taller_mecanico_db.sql)
├── Helpers/              # PaginatedList<T>, ImagenHelper (magic bytes) y ClaimsPrincipalExtensions
├── Hubs/                 # TallerHub (SignalR en tiempo real)
├── Migrations/           # Migraciones de Entity Framework Core
├── Models/               # 13 entidades de dominio y enumeraciones de estado
├── Repositorios/         # Capa de acceso a datos e interfaces (DI Scoped)
├── Services/             # DemoDataService (entorno demo seguro y reseteable)
├── Tests/                # 33 pruebas automatizadas con xUnit + SQLite in-memory
├── ViewComponents/       # Componentes reutilizables para tableros operativos
├── ViewModels/           # Modelos de vista (Reportes, Últimas OTs, Error)
├── Views/                # Vistas Razor (Tailwind compilado local) y SPA Vue 3 en Proveedor/
├── wwwroot/              # CSS compilado (css/app.css), librerías locales (lib/), JS propio y uploads
├── docs/                 # Diagrama ER (ERD_TallerMecanico.png) y colección Postman
└── Program.cs            # Registro de servicios (Scoped), seguridad (Cookies + JWT) y pipeline
```

---

## 👥 Perfiles Operativos

### 👑 Administrador
- Administración integral de usuarios, empleados, clientes, vehículos, proveedores, herramientas (con galería), repuestos y pedidos de compra.
- Recepción idempotente de pedidos (incrementa automáticamente el stock al marcar `Recibido`).
- Supervisión global de órdenes de trabajo, baja lógica (`Anulada`), notificaciones en vivo en la campanita SignalR y reportes de ingresos (`/Reportes` + exportación CSV).
- Permisos de alta y baja sobre la API REST de repuestos y reseteo del entorno `/Demo` en desarrollo.

### 🧑‍🔧 Empleado (Mecánico)
- Tablero personal y gestión de estado sobre sus órdenes de trabajo asignadas (`MisOTs`), con protección Anti-IDOR (`403`) sobre órdenes ajenas.
- Préstamo exclusivo y devolución de herramientas del pañol (`OtHerramienta`).
- Consumo de repuestos en una OT en reparación con descuento SQL atómico (`OtRepuesto`).
- Solicitud de reposición de repuestos y edición de su propio perfil (email, contraseña ≥ 8 caracteres y avatar).

---

## 📊 Modelo de Datos (ERD)

![Diagrama Entidad-Relación](docs/ERD_TallerMecanico.png)

---

## 🚀 Puesta en Marcha (Quickstart)

### Requisitos previos
- **.NET 8 SDK** o superior
- **MySQL 8+ / MariaDB 10.4+** (por ejemplo mediante XAMPP en el puerto `3306`)

### 1. Clonar el repositorio
```bash
git clone https://github.com/Vitoan/TallerBecerraAguilera.git
cd TallerBecerraAguilera
```

### 2. Inicializar la Base de Datos
1. Iniciar el servicio **MySQL / MariaDB** (`localhost:3306`).
2. Importar `Database/taller_mecanico_db.sql` (crea el esquema `taller_mecanico_db` con sus 13 tablas, claves foráneas y datos iniciales).

### 3. Configurar conexión y clave JWT (`user-secrets`)
Ajustá `ConnectionStrings:DefaultConnection` si tu MySQL difiere del valor local por defecto, y definí la clave de firma JWT (mínimo 32 caracteres) fuera del repositorio:
```bash
dotnet user-secrets set "TokenAuthentication:SecretKey" "TuClaveSecretaDeAlMenos32Caracteres!"
```
*(En producción se inyecta por variable de entorno `TokenAuthentication__SecretKey`.)*

### 4. Iniciar la aplicación
```bash
dotnet run --launch-profile http
```
- **HTTP:** `http://localhost:5144`
- **HTTPS (`--launch-profile https`):** `https://localhost:7129`

Al iniciar, `DbInitializer` aplica migraciones pendientes y crea de forma idempotente las cuentas iniciales de acceso.

---

## 🧪 Datos de Prueba y Entorno Demo (`/Demo`)

### Usuarios de prueba (un usuario por cada rol + segundo mecánico para Anti-IDOR)

| Rol | Email | Contraseña | Persona vinculada / Uso en pruebas |
| :--- | :--- | :--- | :--- |
| **Administrador** | `admin@taller.com` | `Admin123!` | Martín Becerra — acceso total, campanita SignalR, API admin y `/Demo` |
| **Empleado** | `empleado@taller.com` | `Mec123!` | Lucas Aguilera — 12 OTs asignadas (ej. `OT #1` en `En Reparación`) |
| **Empleado (2° mecánico)** | `mecanico2@taller.com` | `Mec123!` | Diego Fernández — 10 OTs asignadas (ej. `OT #13`, útil para probar Anti-IDOR `403` desde Lucas) |

### Resetear el dataset completo en 1 clic (solo en `Development`)
En entorno `Development` (`DemoMode:Enabled = true` en `appsettings.Development.json`, y bloqueado a `localhost`/`127.0.0.1`), como **Administrador** podés ir a **`/Demo`**, escribir **`RESETEAR`** y confirmar. En `Production` (`appsettings.json`), `DemoMode:Enabled` es `false` y el módulo desaparece del menú devolviendo `404`.

Tras resetear, quedan sembradas las **13 tablas** con datos listos para probar cada requisito:
- **22 usuarios** y **22 empleados** · **24 clientes** · **25 vehículos** (ej. `AB123CD - Carlos Mendoza`)
- **6 proveedores** (ej. `Bosch`, protegidos con `RESTRICT` ante borrado con repuestos/pedidos)
- **22 herramientas** (`HER-001`..`HER-022`: 14 `Disponible`, 5 `EnUso`, 3 `EnMantenimiento`) y **4 imágenes PNG** reales en `wwwroot/uploads/herramienta/`
- **28 repuestos** (6 en stock crítico; ej. `REP-001` con stock `2`, `REP-007` con stock `22`)
- **22 órdenes de trabajo** (`Pendientes: 5`, `En Taller: 8`, `Finalizadas: 9`; 12 de Lucas + 10 de Diego), **24 consumos** `ot_repuestos` y **22 préstamos** `ot_herramientas`
- **22 pedidos de compra** (`Pedido #1` en `Pendiente` con `REP-001` para probar recepción idempotente)

### Casos rápidos sugeridos para probar
1. **Select2 AJAX (`/OrdenTrabajo/Create`):** escribir `AB123` en Vehículo y `Lucas` en Empleado (`GET` con `Take(20)`).
2. **Anti-IDOR:** logueado como `empleado@taller.com`, navegar a `/OrdenTrabajo/Details/13` → redirige a `Acceso Restringido` (`403`).
3. **Stock atómico:** como `empleado@taller.com`, en `/Repuesto` usar `2` unidades de `REP-007` sobre `OT #1` → stock pasa de `22` a `20` (intentar `999` es rechazado sin tocar stock).
4. **SignalR en vivo:** abrir Admin en una ventana y Lucas en incógnito; al pasar `OT #1` de `En Reparación` a `Finalizada`, aparece el toast y sube el badge de la campanita flotante del Admin sin recargar.
5. **Vue 3 + `RESTRICT` (`/Proveedor`):** filtrar `"Bosch"`, crear/editar/borrar un proveedor nuevo sin recargar, e intentar borrar uno con pedidos/repuestos (`400 Bad Request`).
6. **Magic Bytes (`/ImagenHerramienta/Create` o `/Usuario/Perfil`):** intentar subir un `.txt` renombrado a `.jpg` → rechazado en servidor.

---

## ✅ Pruebas Automatizadas (xUnit + Postman/Newman)

### 1. Suite xUnit (`33 / 33` tests)
```bash
dotnet test
```
*(Corre íntegramente sobre SQLite relacional in-memory sin requerir MySQL activo.)*

### 2. Colección de API REST en Postman / Newman (`20` requests · `32` assertions)
Importar `docs/TallerAPI.postman_collection.json` en Postman o ejecutarla por CLI contra el servidor corriendo:
```bash
npx --yes newman run docs/TallerAPI.postman_collection.json --env-var "baseUrl=http://localhost:5144"
```

Endpoints principales de la API:
- `POST /api/auth/login` — Emite JWT Bearer (`HS256`, vigencia 2 h).
- `GET /api/RepuestosApi/test` — Verificación de disponibilidad (público).
- `GET /api/RepuestosApi/secure` — Validación de sesión JWT y claims activos (`401` sin token).
- `GET /api/RepuestosApi/stock?page=1&pageSize=50` — Listado paginado de inventario y precios.
- `GET /api/RepuestosApi/stock-bajo?limite=5` — Consulta filtrada de reposición crítica.
- `GET /api/RepuestosApi/{id}` — Detalle de repuesto por identificador.
- `POST /api/RepuestosApi` — Alta de repuesto *(requiere rol `Administrador`, devuelve `201 Created`)*.
- `DELETE /api/RepuestosApi/{id}` — Baja de repuesto *(requiere rol `Administrador`; `409 Conflict` si está referenciado)*.

---

## Autores

**Víctor Angel Aguilera** y **Martín Becerra**
