# Guía de Defensa, Demo Paso a Paso y Banco de Preguntas — TallerBecerraAguilera

Guía práctica en español rioplatense basada en el código real de la rama `demo-reset` y los datos deterministas sembrados por `DemoDataService`.

---

## 1. Antes de empezar (Checklist previo)

1. **MySQL levantado (XAMPP):** abrir XAMPP Control Panel y confirmar `MySQL` en verde (puerto `3306`, base `taller_mecanico_db`).
2. **Clave JWT en `dotnet user-secrets`:**
   ```powershell
   dotnet user-secrets list
   ```
   Debe figurar `TokenAuthentication:SecretKey` (mínimo 32 caracteres). Si falta:
   ```powershell
   dotnet user-secrets set "TokenAuthentication:SecretKey" "ClaveDeDesarrolloLocalSuperSegura2026!"
   ```
3. **`DemoMode:Enabled`:** en `appsettings.Development.json` está en `true`; en `appsettings.json` está en `false` por seguridad.
4. **Levantar la aplicación en desarrollo:**
   ```powershell
   dotnet run --launch-profile http
   ```
   Queda escuchando en `http://localhost:5144` (o `https://localhost:7129` con `--launch-profile https`).
5. **Ejecutar el reseteo de demo antes de arrancar:**
   - Desde la web: entrar como Admin → menú lateral **Resetear Demo** (`/Demo`) → escribir `RESETEAR` → confirmar.
   - Desde Postman: carpeta **2. Autenticación JWT → POST Login Admin** y luego carpeta **5. Demo Reset → POST Demo Reset como Admin**.
6. **Usuarios y contraseñas de demo (sembrados con `PasswordHasher<Usuario>`):**

| Rol | Email | Contraseña | Empleado vinculado | Uso en la demo |
| :--- | :--- | :--- | :--- | :--- |
| **Administrador** | `admin@taller.com` | `Admin123!` | `Id 1` — Martín Becerra | Panel, ABM, pedidos, reportes, demo reset, JWT Admin |
| **Empleado** | `empleado@taller.com` | `Mec123!` | `Id 2` — Lucas Aguilera | Mis OTs, usar repuesto, prestar/devolver herramienta, JWT Empleado |
| **Empleado** | `mecanico2@taller.com` | `Mec123!` | `Id 3` — Diego Fernández | Demostración anti-IDOR (órdenes y préstamos ajenos) |

7. **Postman listo:** importar `docs/TallerAPI.postman_collection.json` (`Taller Mecánico API (JWT) — Suite Final`, 20 requests / 32 assertions) y verificar `baseUrl` (`http://localhost:5144` si corrés perfil HTTP).
8. **⚠️ Riesgo de conexión a internet (CDN):**
   Tailwind CSS (`Views/Shared/_Layout.cshtml:8`), Bootstrap Icons, **Vue 3**, **axios**, **Select2** y **SignalR cliente** (`Views/Home/Index.cshtml:149`) cargan desde CDN externos. **Sin conexión a internet**, el ABM de Proveedores (Vue + axios), los selectores AJAX (Select2) y las alertas en vivo de SignalR no cargan. Verificá tener internet o hotspot móvil antes de pasar a rendir (ver sección 7: Plan B).

---

## 2. Guion de demo (15 a 20 minutos, paso a paso)

```mermaid
flowchart LR
    A["1. Login Admin y Dashboard (R2)"] --> B["2. Proveedores Vue 3 AJAX (R4)"]
    B --> C["3. Nueva OT + Select2 AJAX (R1, R6)"]
    C --> D["4. Paginado y Filtros SQL (R5)"]
    D --> E["5. Pedido y Recepción Stock+ (R1)"]
    E --> F["6. Empleado: Repuesto y Herramienta (R2, R3)"]
    F --> G["7. SignalR en vivo + Avatar (R2)"]
    G --> H["8. Postman Web API JWT (R7)"]
```

### Bloque A — Login, Roles y Dashboard (2 min) — **R2**
- **Qué hacer:** abrir `http://localhost:5144` (redirige a `/Usuario/Login` por `FallbackPolicy`). Ingresar con `admin@taller.com` / `Admin123!`.
- **Qué decir:** *"Toda la app está protegida por defecto con `FallbackPolicy`; nadie entra sin autenticarse. El Admin ve KPIs agregados reales desde SQL: 5 OTs pendientes, 8 en reparación, 9 finalizadas/entregadas y 6 repuestos en stock crítico."*
- **Qué abrir en código:** `Program.cs:44-59` (FallbackPolicy y Cookies), `Controllers/HomeController.cs:24-39`.
- **Qué puede salir mal:** contraseña mal tipeada o MySQL apagado.

### Bloque B — ABM de Proveedores en Vue 3 vía AJAX (2 min) — **R4**
- **Qué hacer:** ir a **Proveedores** (`/Proveedor`). Mostrar los 6 proveedores sembrados (`Autopartes San Luis S.R.L.`, etc.). Crear uno nuevo (ej. `Repuestos Demo S.A.`), editarle el teléfono y eliminarlo sin recargar la página.
- **Qué decir:** *"Todo el CRUD de proveedores corre en Vue 3 consumiendo endpoints JSON con axios y token Anti-Forgery en el header `RequestVerificationToken`, sin recargar la vista."*
- **Qué abrir en código:** `Views/Proveedor/Index.cshtml` y `wwwroot/js/proveedores.js`.
- **Qué puede salir mal:** sin internet falla el CDN de Vue/axios.

### Bloque C — Nueva Orden de Trabajo con Selectores AJAX + SignalR (3 min) — **R1, R6**
- **Qué hacer:** tener **otra pestaña o ventana abierta** en el Dashboard del Admin (`/`). En la primera pestaña ir a **Nueva OT** (`/OrdenTrabajo/Create`). Buscar vehículo escribiendo `AB123` (aparece `AB123CD — Toyota Corolla — Carlos Mendoza`) y empleado escribiendo `Lucas` (`Lucas Aguilera`). Guardar la OT. Mostrar en la otra pestaña cómo llega el toast en vivo de SignalR.
- **Qué decir:** *"Los selectores no traen toda la tabla al HTML: usan Select2 con debounce y mínimo de caracteres consultando al servidor con filtro y límite `Take(20)`. Al guardar la OT, el servidor emite un evento por `TallerHub` y el Dashboard del Admin recibe la notificación en tiempo real."*
- **Qué abrir en código:** `Views/OrdenTrabajo/Create.cshtml`, `Controllers/OrdenTrabajoController.cs:22`, `Hubs/TallerHub.cs`, `wwwroot/js/dashboard-signalr.js`.
- **Qué puede salir mal:** abrir la segunda pestaña sin estar logueado como Admin.

### Bloque D — Paginado real en SQL y filtros combinados (2 min) — **R5**
- **Qué hacer:** ir a **Órdenes de Trabajo** (`/OrdenTrabajo`). Mostrar que hay **5 páginas** (`pageSize = 5`, 22 OTs). Filtrar por Estado `En Reparación` + Patente `AB123` + rango de fechas. Luego mostrar **Clientes** (3 páginas, 24 filas) y **Repuestos** (3 páginas, 28 filas).
- **Qué decir:** *"El paginado se ejecuta en SQL con `PaginatedList<T>.CreateAsync`, aplicando `Where`, `OrderByDescending`, `Skip` y `Take` sobre `IQueryable<T>` con `AsNoTracking()` — nunca traemos toda la tabla a memoria."*
- **Qué abrir en código:** `Controllers/OrdenTrabajoController.cs:33-99`, `Repositorios/OrdenTrabajoRepositorio.cs:15-22`.

### Bloque E — Pedidos de Repuestos y suba automática de stock (2 min) — **R1**
- **Qué hacer:** ir a **Repuestos** y anotar el stock de `REP-001` (`Filtro de aceite Toyota Corolla`, stock inicial `2`). Ir a **Pedidos Compra** (`/PedidoRepuesto`), abrir el **Pedido #1 (`Pendiente`)** y cambiar su estado a **Recibido**. Volver a **Repuestos** y mostrar que el stock de `REP-001` subió automáticamente (y que ya no se puede volver a recibir ni editar).
- **Qué decir:** *"El modelo tiene relación N:M con tabla intermedia `pedido_repuestos` (`DetallePedidoRepuesto`) con clave compuesta `(pedido_id, repuesto_id)`. Al marcar el pedido como Recibido, el stock se incrementa de forma atómica y se bloquea la doble recepción."*
- **Qué abrir en código:** `Models/DetallePedidoRepuesto.cs:7-32`, `Data/ApplicationDbContext.cs:45-46`.

### Bloque F — Imágenes de Herramientas y Avatar (2 min) — **R2, R3**
- **Qué hacer:** ir a **Herramientas** (`/Herramienta`). Abrir la galería de `HER-001` (`Llave dinamométrica 1/2"`), donde ya se ve la imagen sembrada (`demo-her-001.png`). Subir una imagen PNG/JPG válida y luego eliminarla. Ir al perfil de usuario (`/Usuario/Perfil`) y mostrar el avatar (`/uploads/avatars/default.jpg`).
- **Qué decir:** *"Validamos extensión permitida (`.jpg`, `.jpeg`, `.png`, `.webp`) y tamaño máximo (5 MB), guardamos con `Guid` para evitar colisiones y path traversal, y al eliminar el registro borramos también el archivo físico en disco."*
- **Qué abrir en código:** `Repositorios/ImagenHerramientaRepositorio.cs:19-60`, `Controllers/ImagenHerramientaController.cs:37-68`.

### Bloque G — Flujo del Empleado: Usar Repuesto + Préstamo/Devolución (3 min) — **R1, R2**
- **Qué hacer:** cerrar sesión (POST Logout) e ingresar como **Empleado** (`empleado@taller.com` / `Mec123!` — Lucas Aguilera).
  1. Ir a **Mis Órdenes** (`/OrdenTrabajo/MisOTs`, 3 páginas con 12 OTs). Abrir **OT #1** (`EnReparacion`, `AB123CD`).
  2. Registrar uso de `2` unidades de `REP-007` (`Filtro de aire Peugeot 208`, stock `22` → pasa a `20`).
  3. Ir a **Herramientas**, prestar `HER-001` (`Disponible` → pasa a `EnUso`), ir a **Mis Herramientas** y devolverla (`Disponible` nuevamente).
- **Qué decir:** *"El mecánico solo ve sus propias órdenes y préstamos. Al usar un repuesto se valida que la OT le pertenezca, esté en reparación y haya stock suficiente; al prestar una herramienta se garantiza exclusividad."*
- **Qué abrir en código:** `Controllers/OtRepuestoController.cs`, `Controllers/OrdenTrabajoController.cs:102-120`.

### Bloque H — Web API REST con JWT en Postman (3 min) — **R7**
- **Qué hacer:** abrir Postman, seleccionar la colección `Taller Mecánico API (JWT) — Suite Final` y ejecutar **Run collection** (o correr carpetas 1 a 4 para no resetear en medio). Mostrar `200`, `201`, `400`, `401`, `403`, `404` y los **tests `pm.test` en verde**.
- **Qué decir:** *"La API usa `JwtBearerDefaults.AuthenticationScheme` separado de Cookies, firma `HS256` con clave en `user-secrets`, DTO `CreateRepuestoRequest` contra overposting y paginado opcional en `/api/RepuestosApi/stock?page=1&pageSize=5`."*
- **Qué abrir en código:** `Controllers/Api/AuthApiController.cs:34-76`, `Controllers/Api/RepuestosApiController.cs:14-58`, `151-214`.

---

## 3. Demostraciones de seguridad deliberadas (para lucirse)

1. **Anti-IDOR en Órdenes (Empleado → OT ajena):** logueado como `empleado@taller.com` (Lucas, `Id 2`), escribir en la barra `/OrdenTrabajo/Details/13` (la **OT #13** pertenece a Diego Fernández, `Id 3`). Resultado: redirige a `/Home/Restringido` (`403 Forbid`).
2. **Prestar herramienta ya en uso:** intentar prestar `HER-015` (`EnUso`). Resultado: rechazado sin crear segundo préstamo abierto.
3. **Usar más stock del disponible:** en **OT #1**, intentar usar `999` unidades de `REP-001` (tiene stock `2`). Resultado: rechazado y stock intacto.
4. **Subir archivo inválido en ImagenHerramienta:** intentar subir un `.txt` o `.exe` en `/ImagenHerramienta/Create?herramientaId=1`. Resultado: error de validación (`Solo se permiten imágenes JPG, PNG o WEBP de hasta 5 MB`).
5. **API sin token (`401`):** `GET /api/RepuestosApi/secure` o `POST /api/demo/reset` sin header `Authorization` → **`401 Unauthorized`**.
6. **API con token válido sin permiso (`403`):** `POST /api/RepuestosApi` o `POST /api/demo/reset` usando el JWT de `empleado@taller.com` → **`403 Forbidden`**.

---

## 4. Cómo resetear entre ensayos

- **Por pantalla web (Admin):** menú lateral **Resetear Demo** (`/Demo`) → escribir exactamente `RESETEAR` → clic en **Resetear datos de demo**.
- **Por Postman (Admin JWT):** ejecutar `POST Login Admin` (guarda `jwt_token`) y luego `POST /api/demo/reset` (devuelve `200 OK` con el conteo de las 13 tablas).
- **Cuándo conviene:** siempre al terminar un ensayo completo (para volver a tener `REP-001` en stock `2`, `Pedido #1` en `Pendiente`, `HER-001` en `Disponible`, y sin registros extra de prueba).

---

## 5. Banco de preguntas probables del tribunal (42 preguntas)

### A. Modelo relacional y EF Core (R1)

1. **¿Por qué elegiste MySQL + EF Core Code First en lugar de ADO.NET puro?**  
   *Respuesta:* Elegí EF Core Code First porque me permite versionar el esquema con migraciones reproducibles y expresar consultas complejas con LINQ tipado en C#. Al mismo tiempo mantengo el control sobre el SQL generado usando `AsNoTracking()`, proyecciones `.Select()` y verificando planes con `EXPLAIN` y `ToQueryString()`. Además, en el proyecto de pruebas puedo levantar el mismo `ApplicationDbContext` sobre SQLite en memoria sin duplicar mapeos.  
   *Qué abro:* `Data/ApplicationDbContext.cs:6-58`.

2. **¿Cómo resolviste las relaciones muchos a muchos del dominio?**  
   *Respuesta:* Las modelé con entidades intermedias explícitas porque llevan atributos propios del negocio. Por ejemplo, `DetallePedidoRepuesto` mapea `pedido_repuestos` con clave primaria compuesta `(pedido_id, repuesto_id)` más `cantidad_solicitada` y `cantidad_recibida`, y `OtRepuesto` guarda `cantidad_usada` y `empleado_id` con índice único `(ot_id, repuesto_id)`.  
   *Qué abro:* `Data/ApplicationDbContext.cs:45-46`, `Models/DetallePedidoRepuesto.cs:7-32`, `Models/OtRepuesto.cs:7-26`.

3. **¿Qué hace `AsNoTracking()` y por qué lo usás en los listados?**  
   *Respuesta:* Le indica a EF Core que no registre las entidades devueltas en el `ChangeTracker`. En listados de solo lectura como `OrdenTrabajoRepositorio.Query()` o `RepuestosApiController.GetStock()` eso ahorra memoria y CPU porque no hay que rastrear estados ni detectar cambios. Cuando sí voy a modificar una entidad, la cargo con tracking o la marco explícitamente.  
   *Qué abro:* `Repositorios/OrdenTrabajoRepositorio.cs:15-22`, `Controllers/Api/RepuestosApiController.cs:36-38`.

4. **¿Qué es el problema N+1 y cómo lo evitaste?**  
   *Respuesta:* Ocurre cuando traés N filas padre y después disparás una consulta adicional por cada fila para cargar una relación. Lo evité usando carga ansiosa con `.Include()` y `.ThenInclude()` en `OrdenTrabajoRepositorio.Query()`, y en la API proyectando directamente con `.Select()` para que EF Core genere un único `LEFT JOIN` en SQL.  
   *Qué abro:* `Repositorios/OrdenTrabajoRepositorio.cs:15-22`, `Controllers/Api/RepuestosApiController.cs:47-55`.

5. **¿Por qué usaste `decimal(10,2)` para precios y `decimal(5,2)` para horas en vez de `double` o `float`?**  
   *Respuesta:* Porque `double` y `float` usan punto flotante binario y generan errores de redondeo en montos de dinero. Con `decimal` en C# mapeado a `decimal(10,2)` en MySQL garantizo precisión exacta en precios unitarios, reportes de facturación y horas estimadas.  
   *Qué abro:* `Models/Repuesto.cs:20-21`, `Models/OrdenTrabajo.cs:46-49`.

6. **¿Cómo protegés la integridad referencial cuando alguien quiere borrar un repuesto usado en una OT?**  
   *Respuesta:* En la base de datos existen claves foráneas y además en el repositorio validamos referencias antes de borrar. Si un repuesto está referenciado en órdenes o pedidos, el repositorio lanza `InvalidOperationException` y la API responde `409 Conflict` con un mensaje claro en lugar de explotar con un `500`.  
   *Qué abro:* `Controllers/Api/RepuestosApiController.cs:200-207`.

7. **¿Por qué no pusiste los datos de demo en una migración con `HasData`?**  
   *Respuesta:* Porque `HasData` mezcla datos de prueba con el historial del esquema y no permite resetear sin borrar y recrear migraciones. Con `DemoDataService` (Scoped) los datos son deterministas, idempotentes y reseteables bajo demanda sin ensuciar `__EFMigrationsHistory` ni tocar producción.  
   *Qué abro:* `Services/DemoDataService.cs:81-101`.

### B. Seguridad, Autenticación y Roles (R2)

8. **¿Cómo evitás que alguien acceda a una ruta nueva si te olvidás de poner `[Authorize]`?**  
   *Respuesta:* Configuré una `FallbackPolicy` en `Program.cs` que exige usuario autenticado en toda la aplicación por defecto. De esa manera, cualquier acción nueva nace protegida automáticamente y solo queda pública si agrego explícitamente `[AllowAnonymous]`, como en el login o en `/api/RepuestosApi/test`.  
   *Qué abro:* `Program.cs:44-49`.

9. **¿Cómo guardás las contraseñas en la base de datos?**  
   *Respuesta:* Nunca guardo texto plano ni hashes caseros con MD5/SHA. Uso `PasswordHasher<Usuario>` de ASP.NET Core Identity, que aplica PBKDF2 con salt aleatorio por usuario y verifica en tiempo constante con `VerifyHashedPassword`.  
   *Qué abro:* `Program.cs:41`, `Controllers/Api/AuthApiController.cs:45-47`.

10. **¿Qué es IDOR y dónde lo prevenís en el proyecto?**  
    *Respuesta:* IDOR (Insecure Direct Object Reference) pasa cuando un usuario cambia un ID en la URL para ver o modificar recursos de otro. En `OrdenTrabajoController.Details`, `OtRepuestoController` y `OtHerramientaController`, si el usuario no es `Administrador`, verifico que el `EmpleadoId` dueño de la orden o préstamo coincida con el empleado vinculado al claim `Id` del usuario logueado; si no coincide, devuelvo `Forbid()` (`403`).  
    *Qué abro:* `Controllers/OrdenTrabajoController.cs:102-120`, `Controllers/OtRepuestoController.cs`.

11. **¿Qué diferencia hay entre Autenticación y Autorización, y entre `401` y `403`?**  
    *Respuesta:* Autenticación identifica quién sos (`UseAuthentication`); autorización valida qué podés hacer (`UseAuthorization`). Por eso `401 Unauthorized` significa que no presentaste credenciales válidas (o falta el JWT), mientras que `403 Forbidden` significa que sí estás autenticado (por ejemplo como `Empleado`), pero no tenés el rol `Administrador` requerido por el endpoint.  
    *Qué abro:* `Program.cs:164-165`, `Controllers/Api/RepuestosApiController.cs:17`, `160`.

12. **¿Por qué el Logout debe ser `POST` con `[ValidateAntiForgeryToken]` y no `GET`?**  
    *Respuesta:* Porque si el logout fuera `GET`, cualquier página maliciosa podría incrustar `<img src=".../Usuario/Logout">` y cerrarle la sesión a la víctima (CSRF de logout). Hacerlo por `POST` con token Anti-Forgery garantiza que el cierre de sesión provenga de un formulario legítimo de nuestra propia app.  
    *Qué abro:* `Views/Shared/_Layout.cshtml` (botón Logout) y `Controllers/UsuarioController.cs`.

13. **¿Cómo prevenís XSS e Inyección SQL en tu aplicación?**  
    *Respuesta:* Contra XSS, Razor escapa automáticamente toda expresión `@Model.Propiedad` en HTML y en Vue usamos interpolación `{{ }}` en vez de `v-html`. Contra Inyección SQL, todas las consultas pasan por LINQ/EF Core parametrizado; en los únicos lugares con SQL crudo (`DemoDataService`), las sentencias son constantes estáticas internas sin ninguna entrada de usuario.  
    *Qué abro:* `Services/DemoDataService.cs:18-50`.

14. **¿Qué es over-posting (mass assignment) y cómo lo frenás?**  
    *Respuesta:* Ocurre cuando un atacante envía campos extra en el body (como `rol="Administrador"` o `id`) y el model binder los pisa en la entidad EF Core. Lo prevengo recibiendo DTOs acotados como `CreateRepuestoRequest` en la API y mapeando explícitamente solo los campos editables en los controladores MVC, preservando campos sensibles como `UsuarioId`, `Created_at` o `Estado`.  
    *Qué abro:* `Controllers/Api/RepuestosApiController.cs:151-174`, `Tests/StockYPaginadoTests.cs` (`EmpleadoEdit_PreservaUsuarioIdYCreatedAt`).

15. **¿Cómo evitás la enumeración de usuarios en el login?**  
    *Respuesta:* En `AuthApiController.Login`, tanto si el email no existe como si la contraseña falla, devuelvo exactamente el mismo código `401` y el mismo mensaje genérico `"Credenciales inválidas."`. Así un atacante no puede distinguir qué correos están registrados en el sistema.  
    *Qué abro:* `Controllers/Api/AuthApiController.cs:41-47`.

### C. Archivos e Imágenes (R3)

16. **¿Qué validaciones hacés al subir imágenes de herramientas o avatares?**  
    *Respuesta:* Valido que el archivo no esté vacío, que no supere los 5 MB y que la extensión esté en una lista blanca (`.jpg`, `.jpeg`, `.png`, `.webp`). Además genero un nombre nuevo con `Guid.NewGuid()` en lugar de usar `FileName` del cliente, lo que evita sobrescrituras y ataques de path traversal.  
    *Qué abro:* `Repositorios/ImagenHerramientaRepositorio.cs:23-39`.

17. **¿Qué pasa con los archivos físicos cuando se borra una imagen o se resetea la demo?**  
    *Respuesta:* Al eliminar una `ImagenHerramienta`, el repositorio borra primero el archivo físico en `wwwroot/uploads/herramienta/` y luego la fila en BD para no dejar archivos huérfanos. En `DemoDataService.ResetAsync()` también limpiamos `uploads/herramienta/` y los avatares subidos, protegiendo siempre `default.jpg`.  
    *Qué abro:* `Repositorios/ImagenHerramientaRepositorio.cs:55-65`, `Services/DemoDataService.cs:737-764`.

18. **¿Por qué guardás la ruta relativa (`/uploads/...`) en la BD y no el binario `BLOB`?**  
    *Respuesta:* Guardar binarios en MySQL infla el tamaño de la base, vuelve lentos los backups y sobrecarga las consultas. Guardar el archivo en `wwwroot/uploads/` y almacenar solo la URL relativa permite que `UseStaticFiles()` sirva las imágenes directo desde disco con mucho mejor rendimiento.  
    *Qué abro:* `Models/ImagenHerramienta.cs:9`, `Program.cs:160`.

### D. Vue 3 y AJAX (R4 y R6)

19. **¿Por qué separaste la lógica de Vue de Proveedores a `wwwroot/js/proveedores.js`?**  
    *Respuesta:* Para mantener las vistas Razor limpias (solo marcado HTML/plantilla), facilitar el debugging en DevTools y aprovechar el cacheo del navegador con `asp-append-version="true"`. La vista solo expone el contenedor `#app` y el token antiforgery, y el JS maneja el estado reactivo y las llamadas `axios`.  
    *Qué abro:* `Views/Proveedor/Index.cshtml`, `wwwroot/js/proveedores.js`.

20. **¿Cómo protegés los endpoints AJAX de Proveedores contra CSRF?**  
    *Respuesta:* En la vista renderizamos `@Html.AntiForgeryToken()` y desde `proveedores.js` leemos ese token y lo enviamos en el header `RequestVerificationToken` en cada `POST`, `PUT` o `DELETE` de axios. En el servidor, las acciones tienen `[ValidateAntiForgeryToken]` y `[Authorize(Roles = "Administrador")]`.  
    *Qué abro:* `wwwroot/js/proveedores.js`, `Controllers/ProveedorController.cs`.

21. **¿Cómo funcionan los selectores AJAX en Crear/Editar Orden de Trabajo?**  
    *Respuesta:* Usan Select2 configurado con transporte `ajax`, `delay` (debounce) para no disparar un request en cada tecla y mínimo de caracteres. En el backend los endpoints filtran sobre `IQueryable` y limitan resultados con `.Take(20)`, y en la vista de Edición precargamos la opción seleccionada actual para no perder el valor guardado.  
    *Qué abro:* `Views/OrdenTrabajo/Create.cshtml`, `Views/OrdenTrabajo/Edit.cshtml`.

### E. Paginado real en servidor (R5)

22. **¿Cómo me demostrás que el paginado no trae toda la tabla a memoria?**  
    *Respuesta:* `PaginatedList<T>.CreateAsync` recibe un `IQueryable<T>`, ejecuta un `COUNT(*)` y luego `Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync()`. Eso traduce a `LIMIT` y `OFFSET` en MySQL, lo cual comprobé ejecutando `.ToQueryString()` sobre `OrdenTrabajoController.Index`.  
    *Qué abro:* `Controllers/OrdenTrabajoController.cs:43-89`, `Helpers/PaginatedList.cs`.

23. **¿Qué pasa si un usuario manipula la URL y pasa `pageNumber=0` o `pageNumber=-5`?**  
    *Respuesta:* `PaginatedList<T>.CreateAsync` normaliza cualquier `pageIndex < 1` a página `1`, y en la API `RepuestosApiController.GetStock` acota `page < 1` a `1` y aplica `Math.Clamp(pageSize, 1, 200)` para evitar pedidos abusivos de miles de filas. Tenemos incluso un `[Theory]` en xUnit que verifica ambos casos.  
    *Qué abro:* `Controllers/Api/RepuestosApiController.cs:40-45`, `Tests/StockYPaginadoTests.cs` (`PaginatedList_CreateAsync_PageIndexMenorAUno_NormalizaAPaginaUno`).

24. **¿Cómo conservás los filtros activos al cambiar de página?**  
    *Respuesta:* En `OrdenTrabajoController.Index` guardo `Estado`, `Patente`, `Empleado`, `FechaDesde` y `FechaHasta` en `ViewBag` y los paso en los enlaces de paginación (`asp-route-*`). Así al pasar de la página 1 a la 2 no se pierden los criterios de búsqueda.  
    *Qué abro:* `Controllers/OrdenTrabajoController.cs:92-96`, `Views/OrdenTrabajo/Index.cshtml`.

### F. Web API y JWT (R7)

25. **¿Cómo conviven Cookies (MVC) y JWT (API) en el mismo proyecto sin chocarse?**  
    *Respuesta:* En `Program.cs` configuro `CookieAuthenticationDefaults` como esquema por defecto para las vistas MVC y agrego `.AddJwtBearer(...)` para la API. En `RepuestosApiController` y `DemoApiController` especifico explícitamente `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]`, así la API devuelve `401`/`403` JSON en vez de redirigir a `/Usuario/Login`.  
    *Qué abro:* `Program.cs:52-76`, `Controllers/Api/RepuestosApiController.cs:17`.

26. **¿Dónde está la clave secreta del JWT y qué pasa si falta al arrancar?**  
    *Respuesta:* En `appsettings.json` la dejé vacía a propósito para que nunca se suba al repositorio. Localmente vive en `dotnet user-secrets` (y en un servidor iría en variable de entorno `TokenAuthentication__SecretKey`). Si falta al iniciar, `Program.cs` falla rápido lanzando una excepción explícita en lugar de arrancar inseguro.  
    *Qué abro:* `Program.cs:62-64`, `appsettings.json:5-9`.

27. **¿Por qué JWT es stateless y qué desventaja tiene?**  
    *Respuesta:* Es stateless porque el servidor no guarda sesiones en memoria: valida la firma HMAC-SHA256 y los claims (`exp`, `iss`, `aud`, `role`) directamente del token en cada request. Su desventaja principal es que revocar un token antes de que expire (2 horas en nuestro caso) requiere una lista negra o refresh tokens; por eso mantenemos tiempos de expiración cortos.  
    *Qué abro:* `Controllers/Api/AuthApiController.cs:49-75`.

28. **¿Qué valida tu colección de Postman cuando corrés Collection Runner?**  
    *Respuesta:* Corre 20 requests con 32 assertions `pm.test`: verifica endpoint público (`200`), rechazos sin token (`401`), login vacío (`400`) e inválido (`401`), login Admin y Empleado guardando tokens en variables, paginado y stock bajo, validación de DTO (`400`), bloqueo de escritura a Empleado (`403`), ciclo `POST`→`GET`→`DELETE`→`404` auto-limpiable y el reseteo de demo.  
    *Qué abro:* `docs/TallerAPI.postman_collection.json`.

### G. SignalR y Tiempo Real

29. **¿Cómo funciona la notificación en tiempo real con SignalR en tu proyecto?**  
    *Respuesta:* Registré `AddSignalR()` y mapeé `TallerHub` en `/tallerHub` protegido con `[Authorize(Roles = "Administrador")]`. Cuando se crea o actualiza una orden, `OrdenTrabajoController` inyecta `IHubContext<TallerHub>` y envía el aviso a los clientes conectados, y `wwwroot/js/dashboard-signalr.js` lo renderiza como toast en el Dashboard del Admin.  
    *Qué abro:* `Program.cs:22`, `170`, `Hubs/TallerHub.cs`, `wwwroot/js/dashboard-signalr.js`.

30. **¿Qué pasa si se corta la conexión o el cliente no puede cargar el CDN de SignalR?**  
    *Respuesta:* El cliente configura `.withAutomaticReconnect()` para reconectar solo ante cortes breves, y al inicio de `dashboard-signalr.js` valida `if (typeof signalR === "undefined") return;` para degradar sin romper el resto del Dashboard si el CDN no cargó.  
    *Qué abro:* `wwwroot/js/dashboard-signalr.js`, `Views/Home/Index.cshtml:148-151`.

### H. Pruebas automatizadas (xUnit)

31. **¿Qué cubre tu suite de pruebas automatizadas y por qué usás SQLite en memoria?**  
    *Respuesta:* Tengo 24 tests xUnit que cubren reglas críticas de negocio y seguridad: descuento de stock, recepción sin duplicar, préstamos exclusivos, anti-IDOR en órdenes y herramientas, preservación de campos en edición, paginado, exportación CSV, invariantes de demo, idempotencia del reseteo y `404` cuando `DemoMode` está apagado. Uso SQLite relacional en memoria porque valida claves foráneas y constraints reales (a diferencia de EF InMemory) y corre en pocos segundos sin ensuciar MySQL.  
    *Qué abro:* `Tests/StockYPaginadoTests.cs:18-40`, `Tests/DemoDataTests.cs`.

32. **¿Cómo probás que un cambio no rompió lo anterior?**  
    *Respuesta:* Corro `dotnet build -m:1 /nr:false` y `dotnet test -m:1 /nr:false` (24/24 en verde), y además puedo ejecutar la colección completa de Postman desde consola con `npx newman run docs/TallerAPI.postman_collection.json` contra el servidor real.  
    *Qué abro:* `Tests/StockYPaginadoTests.cs`, `Tests/DemoDataTests.cs`.

### I. Mecanismo de Demo y Reseteo (Sección 5.3)

33. **¿Por qué existe un endpoint que borra todos los datos de la base?**  
    *Respuesta:* Existe exclusivamente como herramienta de desarrollo y ensayo de defensa para volver a un estado determinista y conocido entre prueba y prueba, sin tener que importar dumps SQL a mano ni arrastrar datos sucios. Nunca está pensado para habilitarse en producción.  
    *Qué abro:* `Services/DemoDataService.cs:5-15`.

34. **¿Es seguro tener ese endpoint en el código? ¿Qué pasa si alguien lo llama en producción?**  
    *Respuesta:* Sí, porque tiene cinco capas de defensa: primero, `DemoMode:Enabled` es `false` por defecto en `appsettings.json` (si está apagado, tanto `/Demo` como `/api/demo/reset` devuelven `404 NotFound` para ni siquiera revelar que existen); segundo, `DemoDataService` inspecciona el host de la cadena de conexión y rechaza cualquier servidor que no sea `localhost` o `127.0.0.1`; tercero, exige rol `Administrador`; cuarto, solo acepta `POST` (con Anti-Forgery + confirmación escribiendo `RESETEAR` en MVC, y JWT en la API); y quinto, registra auditoría en `ILogger`.  
    *Qué abro:* `appsettings.json:13-15`, `Controllers/DemoController.cs:20-38`, `Controllers/Api/DemoApiController.cs:26-34`, `Services/DemoDataService.cs:666-696`.

35. **¿Cómo evitás errores de Foreign Key al borrar las 13 tablas?**  
    *Respuesta:* Borro dentro de una transacción en orden topológico estricto de hijos a padres: primero las tablas intermedias y hojas (`ot_repuestos`, `ot_herramientas`, `pedido_repuestos`, `imagenherramienta`), luego las entidades dependientes (`ordenes_trabajo`, `pedidos_repuestos`, `repuesto`, `vehiculo`, `herramienta`), después `empleado` (que referencia a `usuario`) y finalmente las raíces (`usuario`, `cliente`, `proveedor`). Si algo falla en el medio, el `catch` hace `RollbackAsync()`.  
    *Qué abro:* `Services/DemoDataService.cs:18-35`, `620-660`.

36. **¿Por qué reiniciás los `AUTO_INCREMENT` fuera de la transacción de borrado?**  
    *Respuesta:* Porque en MySQL/MariaDB las sentencias DDL como `ALTER TABLE ... AUTO_INCREMENT = 1` disparan un commit implícito. Si las pusiera adentro de la transacción, rompería la atomicidad del borrado. Por eso primero hago `CommitAsync()` del borrado, después reinicio los contadores (usando `ALTER TABLE` en MySQL y `sqlite_sequence` en SQLite) y recién entonces siembro en una segunda transacción, asegurando que `Empleado` 1 y 2 vuelvan a quedar vinculados a Admin y Empleado.  
    *Qué abro:* `Services/DemoDataService.cs:654-664`, `713-736`.

37. **¿Por qué usaste `DELETE FROM` en lugar de `ExecuteDeleteAsync` para MySQL/MariaDB?**  
    *Respuesta:* Al probarlo en vivo contra XAMPP (MariaDB 10.4), el proveedor Oracle `MySql.EntityFrameworkCore` tradujo `ExecuteDeleteAsync()` a `DELETE FROM \`ot_repuestos\` AS \`o\``, sintaxis de alias válida en MySQL 8 pero rechazada por MariaDB 10.4. Lo resolví encapsulando SQL constante `DELETE FROM \`tabla\`;` para MySQL/MariaDB y conservando `ExecuteDeleteAsync()` para SQLite, manteniendo cero warnings `EF1002`.  
    *Qué abro:* `Services/DemoDataService.cs:18-34`, `628-652`.

### J. Puntos flojos y autocrítica honesta (lo que el profe siempre busca)

38. **¿Cuál es el punto flojo más visible de tu frontend hoy?**  
    *Respuesta:* Que Tailwind CSS, Vue 3, axios, Select2 y el cliente de SignalR cargan desde CDN externos. En un entorno sin internet el sistema pierde estilos, el ABM de proveedores y los selectores AJAX. Como mejora siguiente, bajaría esos bundles a `wwwroot/lib/` o usaría un build local con Vite/Tailwind CLI.  
    *Qué abro:* `Views/Shared/_Layout.cshtml:8`, `Views/Home/Index.cshtml:149`.

39. **¿Qué limitación tiene tu paginado con `OFFSET` si la tabla creciera a millones de filas?**  
    *Respuesta:* `OFFSET` obliga a MySQL a recorrer y descartar las filas anteriores en páginas muy altas, y en `ordenes_trabajo` hoy falta un índice compuesto sobre `(Estado, fecha_ingreso)` (vimos `Using filesort` en el `EXPLAIN` sobre la tabla chica de desarrollo). Para escala grande agregaría ese índice compuesto y evaluaría paginado por cursor (*keyset pagination*).  
    *Qué abro:* `Controllers/OrdenTrabajoController.cs:46-89`.

40. **¿Por qué los filtros de `OrdenTrabajoController.Index` usan `.ToLower().Contains(...)`?**  
    *Respuesta:* Para garantizar búsqueda case-insensitive tanto en MySQL como en SQLite. Soy consciente de que `LOWER(col)` y `LOCATE` impiden usar un índice B-Tree estándar sobre `patente` o `Nombre`; en producción con alto volumen aprovecharía la colación case-insensitive de MySQL (`utf8mb4_unicode_ci`) y prefijo `LIKE 'abc%'` o índice Full-Text.  
    *Qué abro:* `Controllers/OrdenTrabajoController.cs:54-69`.

41. **¿Qué te faltaría para llevar este proyecto a producción real?**  
    *Respuesta:* Cuatro cosas concretas: 1) mantener `DemoMode:Enabled = false` y secreto JWT en Vault/variables de entorno; 2) empaquetar assets estáticos localmente sin depender de CDNs; 3) agregar rate limiting en `/api/auth/login` y refresh tokens; y 4) separar las migraciones del arranque de `Program.cs` hacia un pipeline CI/CD.  
    *Qué abro:* `Program.cs:90-156`, `appsettings.json:13-15`.

42. **¿Cómo manejás concurrencia si dos mecánicos intentan usar el último repuesto al mismo tiempo?**  
    *Respuesta:* Hoy validamos el stock dentro del repositorio antes de descontar y persistir, lo que alcanza para el alcance de Laboratorio II. Si hubiera alta concurrencia real, agregaría un token de concurrencia (`[Timestamp]` / `RowVersion`) o un `UPDATE ... WHERE cantidad_stock >= @cant` atómico en SQL para evitar condiciones de carrera (*race conditions*).  
    *Qué abro:* `Repositorios/OtRepuestoRepositorio.cs`.

---

## 6. 10 cambios en vivo probables (y cómo resolverlos en 2 minutos)

| # | Cambio pedido en vivo | Archivos a tocar | Pasos concretos | Cómo comprobarlo |
| :--- | :--- | :--- | :--- | :--- |
| 1 | **Cambiar `pageSize` de Órdenes de 5 a 8** | `Controllers/OrdenTrabajoController.cs:41` y `:208` | Cambiar `int pageSize = 5;` por `8`. | Recargar `/OrdenTrabajo` → pasa de 5 páginas a 3 páginas. |
| 2 | **Agregar filtro por Cliente (DNI o apellido) en Órdenes** | `Controllers/OrdenTrabajoController.cs:33-99`, `Views/OrdenTrabajo/Index.cshtml` | Sumar parámetro `string? cliente = null`, aplicar `.Where(o => o.Vehiculo!.Cliente!.Apellido.ToLower().Contains(c))`, pasar `ViewBag.Cliente` y agregar `<input name="cliente">`. | Filtrar por `Mendoza` → solo OTs de Carlos Mendoza. |
| 3 | **Restringir Reportes CSV o Excel solo a Admin** | `Controllers/ReportesController.cs` | Verificar/agregar `[Authorize(Roles = "Administrador")]` a nivel clase o acción. | Entrar como `empleado@taller.com` e ir a `/Reportes/ExportarCsv` → `403`. |
| 4 | **Agregar campo `Observaciones` en `CreateRepuestoRequest` o `Repuesto`** | `Models/Repuesto.cs`, `Controllers/Api/RepuestosApiController.cs`, `Views/Repuesto/*.cshtml` | Agregar propiedad nullable, crear migración `dotnet ef migrations add AddRepuestoObs` y aplicar `database update`. | Crear repuesto en Postman y verificar campo en `GET /{id}`. |
| 5 | **Nuevo endpoint `GET /api/RepuestosApi/sin-proveedor`** | `Controllers/Api/RepuestosApiController.cs` | Agregar `[HttpGet("sin-proveedor")]` filtrando `.AsNoTracking().Where(r => r.proveedorId == null)`. | Llamar con JWT en Postman → devuelve `REP-028`. |
| 6 | **Permitir que el Empleado vea el stock en la API pero bloquearle `stock-bajo`** | `Controllers/Api/RepuestosApiController.cs:120` | Agregar `[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrador")]` sobre `StockBajo`. | En Postman con `jwt_empleado` → `403`; con `jwt_token` → `200`. |
| 7 | **Cambiar el límite por defecto de `stock-bajo` de 5 a 3** | `Controllers/Api/RepuestosApiController.cs:121` | Cambiar `int limite = 5` por `int limite = 3`. | `GET /api/RepuestosApi/stock-bajo` → devuelve solo los de stock `<= 3` (`REP-001`, `REP-002`, `REP-004`). |
| 8 | **Agregar columna o dato en el CSV exportado** | `Controllers/ReportesController.cs`, `Tests/StockYPaginadoTests.cs` | Agregar columna en encabezado y fila del `StringBuilder` y actualizar el assert del test CSV. | Descargar CSV y correr `dotnet test`. |
| 9 | **Cambiar tiempo de expiración del JWT de 2h a 30 min** | `Controllers/Api/AuthApiController.cs:51` | Cambiar `DateTime.UtcNow.AddHours(2)` a `DateTime.UtcNow.AddMinutes(30)`. | Hacer `POST /api/auth/login` y verificar campo `expiracion`. |
| 10 | **Apagar el modo demo en vivo** | `appsettings.Development.json:3` | Cambiar `"Enabled": false` y reiniciar `dotnet run`. | El enlace "Resetear Demo" desaparece del menú y `/Demo` + `POST /api/demo/reset` devuelven `404`. |

---

## 7. Plan B (contingencias durante la defensa)

- **Falla MySQL / XAMPP no arranca:** revisar si otro servicio usa el puerto `3306` (`netstat -ano | findstr 3306`), reiniciar MySQL en XAMPP. Mientras tanto, mostrar los **24 tests xUnit** (`dotnet test -m:1 /nr:false`) que corren en memoria con SQLite sin depender de XAMPP.
- **Se corta internet (fallan CDNs de Vue / Select2 / SignalR):** conectar hotspot del celular inmediatamente. Si no hay señal, explicar la arquitectura mostrando `wwwroot/js/proveedores.js`, `Views/OrdenTrabajo/Create.cshtml`, `wwwroot/js/dashboard-signalr.js`, y demostrar toda la API REST en local con Postman/Newman (que no usa CDN).
- **Error `Falta configurar TokenAuthentication:SecretKey`:** ejecutar en consola:
  ```powershell
  dotnet user-secrets set "TokenAuthentication:SecretKey" "ClaveDeDesarrolloLocalSuperSegura2026!"
  ```
  y volver a correr `dotnet run`.
- **Error de migración o datos corrompidos en mitad de la demo:** correr `POST /api/demo/reset` desde Postman (tarda ~1 segundo) o desde `/Demo` escribiendo `RESETEAR` para recuperar el estado limpio inicial.
- **Error de certificado HTTPS en Postman:** cambiar `baseUrl` a `http://localhost:5144` (levantando con `dotnet run --launch-profile http`) o desactivar *Enable SSL certificate verification* en Postman Settings.
