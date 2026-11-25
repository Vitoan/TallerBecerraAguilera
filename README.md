# 🔧 Proyecto Taller Mecánico – Gestión Operativa y Administrativa

![ASP.NET](https://img.shields.io/badge/Backend-ASP.NET%20Core%208-blue?logo=dotnet)
![MySQL](https://img.shields.io/badge/Database-MySQL%20%2F%20MariaDB-blue?logo=mysql)
![Tailwind](https://img.shields.io/badge/Frontend-Razor%20%2B%20Tailwind%20%2F%20Bootstrap-purple)
![Vue.js](https://img.shields.io/badge/Frontend-Vue.js%203-green?logo=vue.js)
![JWT](https://img.shields.io/badge/Seguridad-Cookies%20%2B%20JWT-orange?logo=jsonwebtokens)

---

## 📘 Descripción

El **Proyecto Taller Mecánico** es una aplicación web desarrollada con **ASP.NET Core MVC (.NET 8)** y **Entity Framework Core (MySQL)** que informatiza la gestión operativa y administrativa de un taller mecánico automotor.

Permite administrar **empleados, usuarios, clientes, vehículos, órdenes de trabajo (OT), herramientas (con imágenes), repuestos, proveedores y pedidos**, con control automático de stock, préstamo/devolución de herramientas y tablero de reportes.

---

## ✅ Ubicación de los Requerimientos Mínimos (Promoción)

| Requerimiento de la Cátedra | Dónde está implementado |
| :--- | :--- |
| **4+ clases/tablas relacionadas (incluyendo 1:N)** | 13 entidades en `/Models/` y mapeo en `Data/ApplicationDbContext.cs` (`Cliente 1:N Vehiculo`, `Vehiculo 1:N OrdenTrabajo`, `Proveedor 1:N Repuesto`, `Herramienta 1:N ImagenHerramienta`, relaciones N:N en `DetallePedidoRepuesto`, `OtRepuesto`, `OtHerramienta`). |
| **Seguridad con Login, `[Authorize]` y Roles** | `Program.cs` (Cookie Auth + FallbackPolicy), `Controllers/UsuarioController.cs` (Login con `PasswordHasher<Usuario>`), y atributos `[Authorize(Roles = "Administrador")]` / `[Authorize(Roles = "Empleado")]` en todos los controladores. |
| **Avatar en los usuarios** | `Controllers/UsuarioController.cs` (acción `EditarAvatar`) y vista `Views/Usuario/Perfil.cshtml`. Archivos en `wwwroot/uploads/avatars/`. |
| **Uso de archivos adicional al avatar** | `Controllers/ImagenHerramientaController.cs` y `Repositorios/ImagenHerramientaRepositorio.cs` para subir y eliminar fotografías de herramientas en `wwwroot/uploads/herramienta/`. |
| **ABM/CRUD con Vue.js vía AJAX** | `Views/Proveedor/Index.cshtml` (Vue 3 + Axios + Token Anti-Forgery) conectado a `Controllers/ProveedorController.cs` (`GetAll`, `Add`, `Update`, `Delete`). |
| **Listados con paginado en servidor (SQL)** | `Helpers/PaginatedList.cs` (`Skip`/`Take` sobre `IQueryable<T>`), utilizado en `OrdenTrabajoController`, `ClienteController`, `VehiculoController`, `EmpleadoController`, `RepuestoController`, `HerramientaController`, `PedidoRepuestoController` y `UsuarioController`. |
| **Selección de entidades relacionadas vía AJAX** | Select2 con búsqueda remota en `Views/Vehiculo/Create.cshtml` y `Edit.cshtml` (`/Cliente/BuscarClientes`), `Views/OrdenTrabajo/Create.cshtml` y `Edit.cshtml` (vehículos y empleados), `Views/PedidoRepuesto/` y `Views/DetallePedidoRepuesto/Create.cshtml`. |
| **API REST con JWT** | `Controllers/Api/AuthApiController.cs` (`POST /api/auth/login`) y `Controllers/Api/RepuestosApiController.cs` protegido con `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]`. |
| **Colección de Postman** | `/docs/TallerAPI.postman_collection.json` |
| **Base de datos** | `/Database/taller_mecanico_db.sql` (y migración EF Core en `/Migrations/`). |
| **Diagrama ER** | `/docs/ERD_TallerMecanico.png` |

---

## ⚙️ Roles del Sistema

### 👑 Administrador
- Gestión de usuarios, empleados, proveedores (Vue.js), herramientas (y sus imágenes) y catálogo de repuestos.
- Aprobación y recepción de pedidos de repuestos (actualiza stock automáticamente).
- Acceso completo a órdenes de trabajo y tablero de reportes.

### 🧑‍🔧 Empleado (Mecánico)
- Visualización y avance de sus Órdenes de Trabajo asignadas (`MisOTs`).
- Préstamo y devolución de herramientas para una OT (`OtHerramienta`).
- Imputación de repuestos consumidos en una OT con descuento automático de stock (`OtRepuesto`).
- Gestión de su perfil personal, cambio de contraseña y avatar.

---

## 📊 Diagrama de Entidad-Relación (ERD)

![ERD Diagram](docs/ERD_TallerMecanico.png)

---

## ▶️ Cómo Ejecutar el Proyecto

### 1. Clonar el repositorio
```bash
git clone https://github.com/Vitoan/TallerBecerraAguilera.git
cd TallerBecerraAguilera
```

### 2. Importar la Base de Datos (XAMPP / MySQL)
1. Iniciar **MySQL** en XAMPP (puerto `3306`, usuario `root`, sin contraseña).
2. Importar el archivo `/Database/taller_mecanico_db.sql` desde **phpMyAdmin** (crea automáticamente la base `taller_mecanico_db`, tablas, relaciones y datos de prueba).

### 3. Verificar `appsettings.json`
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=taller_mecanico_db;User=root;Password=;Port=3306;"
  },
  "TokenAuthentication": {
    "SecretKey": "EstaEsUnaClaveSuperSeguraDe32Chars!",
    "Issuer": "MiTaller",
    "Audience": "MiTallerUsuarios"
  }
}
```

### 4. Ejecutar el proyecto (.NET 8 SDK)
```bash
dotnet run
```
Acceder en el navegador a:
- **HTTPS:** `https://localhost:7129`
- **HTTP:** `http://localhost:5144`

*(Al iniciar por primera vez, `Program.cs` genera automáticamente los hashes seguros de los usuarios de prueba y los vincula a los empleados).*

---

## 👤 Usuarios de Prueba

| Rol | Email | Contraseña |
| :--- | :--- | :--- |
| **Administrador** | `admin@taller.com` | `Admin123!` |
| **Empleado** | `empleado@taller.com` | `Mec123!` |

---

## 🔑 Pruebas de la API con JWT en Postman

1. Importar en Postman el archivo `/docs/TallerAPI.postman_collection.json`.
2. Ejecutar **`POST Login (Admin - Guarda Token Automático)`** (`POST https://localhost:7129/api/auth/login`). El script de test de Postman guarda automáticamente el token en la variable `{{jwt_token}}`.
3. Probar cualquiera de los endpoints protegidos de `RepuestosApi`:
   - `GET /api/RepuestosApi/secure`
   - `GET /api/RepuestosApi/stock`
   - `GET /api/RepuestosApi/stock-bajo?limite=5`
   - `POST /api/RepuestosApi`
   - `DELETE /api/RepuestosApi/{id}`

---

## 👥 Autores

**Víctor Ángel Aguilera y Martín Becerra**  
📚 Proyecto académico – *Programación Web 2 / Laboratorio II*
