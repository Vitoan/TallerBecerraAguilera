# 🔧 Taller Becerra Aguilera — Sistema de Gestión para Talleres Mecánicos

![ASP.NET](https://img.shields.io/badge/Backend-ASP.NET%20Core%208%20MVC-512BD4?logo=dotnet)
![EF Core](https://img.shields.io/badge/ORM-EF%20Core%208%20%2F%20MySQL-00758F?logo=mysql)
![Frontend](https://img.shields.io/badge/UI-Razor%20%2B%20Tailwind%20CSS%20v3-38B2AC?logo=tailwindcss)
![Vue.js](https://img.shields.io/badge/SPA%20M%C3%B3dulo-Vue.js%203%20%2B%20Axios-4FC08D?logo=vue.js)
![Seguridad](https://img.shields.io/badge/Auth-Cookies%20%2B%20JWT%20Bearer-F59E0B?logo=jsonwebtokens)
![Tests](https://img.shields.io/badge/Tests-xUnit%20%2B%20SQLite%20InMemory-16A34A?logo=dotnet)

Plataforma web integral desarrollada en **.NET 8** para centralizar la operación diaria y la administración comercial de un taller mecánico automotor: recepción de vehículos, seguimiento de órdenes de trabajo (OT), control transaccional de inventario de repuestos, órdenes de compra a proveedores, préstamo de herramientas, reportes de facturación y API REST para integraciones externas.

---

## ✨ Características Principales

- **Gestión operativa punta a punta:** registro de clientes y vehículos, asignación de órdenes de trabajo a mecánicos y trazabilidad en tiempo real por estado (`Pendiente`, `En Reparación`, `Finalizada`, `Entregada`).
- **Inventario transaccional:** descuento atómico de stock al imputar repuestos en una OT, alertas de stock crítico e ingreso automático de mercadería al confirmar la recepción de pedidos a proveedores.
- **Control de pañol y herramientas:** catálogo con galería fotográfica por herramienta y registro auditable de préstamos y devoluciones por empleado.
- **Interfaz ágil y escalable:** listados paginados en servidor SQL, selectores asíncronos remotos (Select2) y panel reactivo en Vue.js 3 para la administración de proveedores sin recargas de página.
- **Seguridad multicapa y API externa:** sesiones web con cookies cifradas, contraseñas con hashing PBKDF2, control de acceso por roles (`Administrador` / `Empleado`), protección CSRF y API REST independiente autenticada con JWT (`HS256`).

---

## 🏗️ Mapa de Módulos y Arquitectura Técnica

| Capacidad del Sistema | Implementación en el Proyecto |
| :--- | :--- |
| **Modelo de Datos Relacional** | 13 entidades en `Models/` mapeadas en `Data/ApplicationDbContext.cs` (`Cliente 1:N Vehiculo`, `Vehiculo 1:N OrdenTrabajo`, `Empleado 1:N OrdenTrabajo`, `Proveedor 1:N Repuesto`, `Herramienta 1:N ImagenHerramienta`; relaciones `N:N` en `DetallePedidoRepuesto` con clave primaria compuesta, `OtRepuesto` y `OtHerramienta`). |
| **Autenticación, Roles y Seguridad** | `Program.cs` (`CookieAuthentication` + `FallbackPolicy`), `Controllers/UsuarioController.cs` (`PasswordHasher<Usuario>` y resolución de identidad desde el claim `Id`), `[ValidateAntiForgeryToken]` en peticiones mutantes y autorización por rol en controladores y endpoints. |
| **Gestión de Perfiles y Avatar** | `Controllers/UsuarioController.cs` (`Perfil`, `EditarAvatar`, `BorrarAvatarAnterior`) y `Views/Usuario/Perfil.cshtml`, con validación de formato (`JPG/PNG/WEBP` hasta `5 MB`) en `wwwroot/uploads/avatars/` y limpieza de archivos reemplazados. |
| **Galería Multimedia de Herramientas** | `Controllers/ImagenHerramientaController.cs`, `Repositorios/ImagenHerramientaRepositorio.cs` y `Controllers/HerramientaController.cs`, con almacenamiento seguro en `wwwroot/uploads/herramienta/` y eliminación sincronizada en disco. |
| **Módulo Reactivo de Proveedores (AJAX)** | `Views/Proveedor/Index.cshtml` (Vue 3 + Axios con token Anti-Forgery en cabecera) conectado a `Controllers/ProveedorController.cs` (`GetAll`, `Add`, `Update`, `Delete`). |
| **Paginación Server-Side (SQL)** | `Helpers/PaginatedList.cs` (`CountAsync` + `Skip`/`Take` sobre `IQueryable<T>`), utilizado en `OrdenTrabajoController` (`Index` y `MisOTs`), `ClienteController`, `VehiculoController`, `EmpleadoController`, `RepuestoController`, `HerramientaController`, `PedidoRepuestoController`, `UsuarioController`, `OtHerramientaController` y `OtRepuestoController`. |
| **Buscadores Asíncronos (Select2)** | Consultas remotas en SQL (`AsNoTracking` + `Take(20)`): `ClienteController.BuscarClientes`, `OrdenTrabajoController.BuscarVehiculos` y `BuscarEmpleados`, `PedidoRepuestoController.GetProveedores` y `GetEmpleados`, `DetallePedidoRepuestoController.GetRepuestos`, `RepuestoController.BuscarProveedores` y `UsuarioController.BuscarEmpleados`. |
| **API REST con JWT** | `Controllers/Api/AuthApiController.cs` (`POST /api/auth/login`) y `Controllers/Api/RepuestosApiController.cs` protegido con `JwtBearerDefaults.AuthenticationScheme`, lectura de stock y operaciones de catálogo restringidas a `Administrador`. |
| **Pruebas Automatizadas** | `Tests/StockYPaginadoTests.cs` (suite xUnit sobre `Microsoft.EntityFrameworkCore.Sqlite` en memoria para reglas de stock, recepción de pedidos y paginación). |

---

## 🗂️ Estructura del Repositorio

```text
TallerBecerraAguilera/
├── Controllers/          # Controladores MVC y endpoints REST en Api/
├── Data/                 # ApplicationDbContext (configuración EF Core, claves e índices)
├── Database/             # Script SQL inicial (taller_mecanico_db.sql)
├── Helpers/              # PaginatedList<T> para paginado en base de datos
├── Migrations/           # Migraciones de Entity Framework Core
├── Models/               # Entidades de dominio y enumeraciones de estado
├── Repositorios/         # Capa de acceso a datos e interfaces para inyección de dependencias
├── Tests/                # Pruebas unitarias automatizadas con xUnit
├── ViewComponents/       # Componentes reutilizables para tableros operativos
├── ViewModels/           # Modelos de vista (Reportes, Últimas OTs, Error)
├── Views/                # Vistas Razor (Tailwind CSS v3) y SPA Vue 3 en Proveedor/
├── docs/                 # Diagrama ER (ERD_TallerMecanico.png) y colección Postman
└── Program.cs            # Registro de servicios (AddScoped), seguridad e inicialización
```

---

## 👥 Perfiles Operativos

### 👑 Administrador
- Administración integral de usuarios, empleados, clientes, vehículos, proveedores, herramientas y catálogo de repuestos.
- Gestión y recepción de pedidos de compra (incrementa automáticamente el stock disponible al marcar el pedido como `Recibido`).
- Supervisión global de órdenes de trabajo, historiales de consumo/préstamos y tablero de reportes de ingresos (`/Reportes`).
- Permisos de alta y baja sobre la API REST de repuestos.

### 🧑‍🔧 Empleado (Mecánico)
- Tablero personal con indicadores y gestión de estado sobre sus órdenes de trabajo asignadas (`MisOTs`).
- Solicitud de préstamo y devolución de herramientas vinculadas a OTs en reparación (`OtHerramienta`).
- Imputación de repuestos consumidos en una OT con descuento automático de stock (`OtRepuesto`).
- Solicitud de reposición de repuestos y administración de su cuenta personal (correo, contraseña y avatar).

---

## 📊 Modelo de Datos (ERD)

![Diagrama Entidad-Relación](docs/ERD_TallerMecanico.png)

---

## 🚀 Puesta en Marcha (Quickstart)

### Requisitos previos
- **.NET 8 SDK** o superior
- **MySQL 8+ / MariaDB** (por ejemplo mediante XAMPP en el puerto `3306`)

### 1. Clonar el repositorio
```bash
git clone https://github.com/Vitoan/TallerBecerraAguilera.git
cd TallerBecerraAguilera
```

### 2. Inicializar la Base de Datos
1. Iniciar el servicio **MySQL**.
2. Importar el archivo `Database/taller_mecanico_db.sql` (crea el esquema `taller_mecanico_db`, sus 13 tablas, claves foráneas y datos iniciales de demostración).

### 3. Configurar conexión y clave JWT (`user-secrets`)
Ajustá `ConnectionStrings:DefaultConnection` en `appsettings.json` si tu MySQL difiere del valor local por defecto, y definí la clave de firma JWT (mínimo 32 caracteres) sin commitearla al repositorio:
```bash
dotnet user-secrets set "TokenAuthentication:SecretKey" "TuClaveSecretaDeAlMenos32Caracteres!"
```
*(En despliegues productivos podés definirla mediante la variable de entorno `TokenAuthentication__SecretKey`).*

### 4. Iniciar la aplicación
```bash
dotnet run --launch-profile https
```
- **HTTPS:** `https://localhost:7129`
- **HTTP:** `http://localhost:5144`

Al iniciar, la aplicación aplica migraciones pendientes y aprovisiona de forma idempotente las cuentas iniciales de acceso:

| Rol | Email | Contraseña |
| :--- | :--- | :--- |
| **Administrador** | `admin@taller.com` | `Admin123!` |
| **Empleado** | `empleado@taller.com` | `Mec123!` |

### 5. Ejecutar pruebas automatizadas
```bash
dotnet test
```
*(Corre íntegramente en memoria con SQLite sin requerir MySQL activo).*

---

## 🔌 API REST e Integración con Postman

1. Importar la colección `docs/TallerAPI.postman_collection.json` en Postman.
2. Ejecutar **`POST Login (Admin - Guarda Token Automático)`** (`POST https://localhost:7129/api/auth/login`), que almacena automáticamente el token Bearer en `{{jwt_token}}`.
3. Endpoints disponibles:
   - `GET /api/RepuestosApi/test` — Verificación de disponibilidad (público).
   - `GET /api/RepuestosApi/secure` — Validación de sesión JWT y claims activos.
   - `GET /api/RepuestosApi/stock` — Listado general de inventario y precios.
   - `GET /api/RepuestosApi/stock-bajo?limite=5` — Consulta filtrada de reposición crítica.
   - `GET /api/RepuestosApi/{id}` — Detalle de repuesto por identificador.
   - `POST /api/RepuestosApi` — Alta de repuesto *(requiere rol `Administrador`)*.
   - `DELETE /api/RepuestosApi/{id}` — Baja de repuesto *(requiere rol `Administrador`; retorna `409 Conflict` si posee movimientos asociados)*.

---

## Autores

**Víctor Ángel Aguilera** y **Martín Becerra**
