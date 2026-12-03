using Microsoft.AspNetCore.Authentication;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;

public class UsuarioController : Controller
{
    private readonly IUsuarioRepositorio _repo;
    private readonly IEmpleadoRepositorio _empleadoRepo;
    private readonly PasswordHasher<Usuario> _hasher;
    private readonly IWebHostEnvironment _env;

    public UsuarioController(
        IUsuarioRepositorio repo,
        IEmpleadoRepositorio empleadoRepo,
        PasswordHasher<Usuario> hasher,
        IWebHostEnvironment env)
    {
        _repo = repo;
        _empleadoRepo = empleadoRepo;
        _hasher = hasher;
        _env = env;
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        var user = await _repo.ObtenerPorEmail(email);
        if (user == null || _hasher.VerifyHashedPassword(user, user.password_hash!, password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Credenciales inválidas.");
            return View();
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.id.ToString()),
            new Claim(ClaimTypes.Name, user.email),
            new Claim(ClaimTypes.Email, user.email),
            new Claim(ClaimTypes.Role, user.rol),
            new Claim("Id", user.id.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Login", "Usuario");
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Index(int pageNumber = 1)
    {
        int pageSize = 10;

        var query = _repo.Query()
                         .OrderBy(u => u.email);

        var paginated = await PaginatedList<Usuario>.CreateAsync(query, pageNumber, pageSize);
        
        return View(paginated);
    }

    [Authorize(Roles = "Administrador")]
    public IActionResult Create()
    {
        return View();
    }

    private const int MinPasswordLength = 8;

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("email,rol,avatar_path")] Usuario model, string password_hash, int? EmpleadoId)
    {
        ModelState.Remove("password_hash");

        if (string.IsNullOrWhiteSpace(password_hash) || password_hash.Length < MinPasswordLength)
        {
            ModelState.AddModelError("password_hash", $"La contraseña debe tener al menos {MinPasswordLength} caracteres.");
        }

        if (!string.IsNullOrWhiteSpace(model.email))
        {
            model.email = model.email.Trim();
            if (await _repo.ObtenerPorEmail(model.email) != null)
            {
                ModelState.AddModelError("email", "Ya existe un usuario con ese correo electrónico.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        model.password_hash = _hasher.HashPassword(model, password_hash);
        await _repo.Crear(model);

        if (EmpleadoId.HasValue)
        {
            var empleado = await _empleadoRepo.GetByIdAsync(EmpleadoId.Value);

            if (empleado != null)
            {
                if (empleado.UsuarioId != null)
                {
                    TempData["Info"] = "El empleado tenía otro usuario asignado. Se reemplazó correctamente.";
                }

                empleado.UsuarioId = model.id;
                await _empleadoRepo.UpdateAsync(empleado);
            }
        }

        return RedirectToAction("Index");
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _repo.ObtenerPorId(id);
        if (user == null) return NotFound();

        var asignado = await _empleadoRepo.GetByUsuarioIdAsync(user.id);

        ViewBag.empleadoActual = asignado?.Id;
        ViewBag.EmpleadoNombre = asignado?.NombreCompleto;
        return View(user);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("id,email,rol,avatar_path")] Usuario model, int? EmpleadoId)
    {
        var user = await _repo.ObtenerPorId(model.id);
        if (user == null) return NotFound();

        ModelState.Remove("password_hash");

        if (!string.IsNullOrWhiteSpace(model.email))
        {
            model.email = model.email.Trim();
            var existente = await _repo.ObtenerPorEmail(model.email);
            if (existente != null && existente.id != model.id)
            {
                ModelState.AddModelError("email", "Ya existe otro usuario con ese correo electrónico.");
            }
        }

        if (!ModelState.IsValid)
        {
            var asignado = await _empleadoRepo.GetByUsuarioIdAsync(user.id);
            ViewBag.empleadoActual = asignado?.Id;
            ViewBag.EmpleadoNombre = asignado?.NombreCompleto;
            return View(model);
        }

        user.email = model.email;
        user.rol = model.rol;
        if (!string.IsNullOrEmpty(model.avatar_path))
            user.avatar_path = model.avatar_path;

        await _repo.Actualizar(user);

        var empleadoActual = await _empleadoRepo.GetByUsuarioIdAsync(model.id);

        if (empleadoActual != null && EmpleadoId != empleadoActual.Id)
        {
            empleadoActual.UsuarioId = null;
            await _empleadoRepo.UpdateAsync(empleadoActual);
        }

        if (EmpleadoId.HasValue && EmpleadoId != empleadoActual?.Id)
        {
            var nuevoEmpleado = await _empleadoRepo.GetByIdAsync(EmpleadoId.Value);

            if (nuevoEmpleado != null)
            {
                if (nuevoEmpleado.UsuarioId != null && nuevoEmpleado.UsuarioId != user.id)
                {
                    TempData["Info"] = "El empleado estaba asignado a otro usuario. Se reasignó correctamente.";
                }

                nuevoEmpleado.UsuarioId = user.id;
                await _empleadoRepo.UpdateAsync(nuevoEmpleado);
            }
        }

        return RedirectToAction("Index");
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ResetPassword(int id)
    {
        var user = await _repo.ObtenerPorId(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string nuevaClave)
    {
        var user = await _repo.ObtenerPorId(id);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(nuevaClave) || nuevaClave.Length < MinPasswordLength)
        {
            ModelState.AddModelError("nuevaClave", $"La nueva contraseña debe tener al menos {MinPasswordLength} caracteres.");
            return View(user);
        }

        user.password_hash = _hasher.HashPassword(user, nuevaClave);
        await _repo.Actualizar(user);
        return RedirectToAction("Index");
    }

    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _repo.ObtenerPorId(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [Authorize(Roles = "Administrador")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _repo.Eliminar(id);
        return RedirectToAction("Index");
    }

    [Authorize]
    public async Task<IActionResult> Perfil()
    {
        if (!User.TryGetUserId(out int id)) return Forbid();
        var user = await _repo.ObtenerPorId(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarDatosPersonales(string email)
    {
        if (!User.TryGetUserId(out int userId)) return Forbid();

        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "El email es obligatorio.";
            return RedirectToAction("Perfil");
        }

        var emailTrim = email.Trim();
        var existente = await _repo.ObtenerPorEmail(emailTrim);
        if (existente != null && existente.id != userId)
        {
            TempData["Error"] = "Ya existe otro usuario con ese correo electrónico.";
            return RedirectToAction("Perfil");
        }

        var user = await _repo.ObtenerPorId(userId);
        if (user == null) return NotFound();

        user.email = emailTrim;
        await _repo.Actualizar(user);

        TempData["Success"] = "Datos actualizados correctamente.";
        return RedirectToAction("Perfil");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarClave(string ClaveActual, string NuevaClave, string ConfirmarClave)
    {
        if (!User.TryGetUserId(out int userId)) return Forbid();

        var user = await _repo.ObtenerPorId(userId);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(NuevaClave) || NuevaClave.Length < MinPasswordLength)
        {
            TempData["Error"] = $"La nueva contraseña debe tener al menos {MinPasswordLength} caracteres.";
            return RedirectToAction("Perfil");
        }

        if (NuevaClave != ConfirmarClave)
        {
            TempData["Error"] = "Las contraseñas no coinciden.";
            return RedirectToAction("Perfil");
        }

        var result = _hasher.VerifyHashedPassword(user, user.password_hash!, ClaveActual);
        if (result == PasswordVerificationResult.Failed)
        {
            TempData["Error"] = "La contraseña actual es incorrecta.";
            return RedirectToAction("Perfil");
        }

        user.password_hash = _hasher.HashPassword(user, NuevaClave);
        await _repo.Actualizar(user);

        TempData["Success"] = "Contraseña actualizada.";
        return RedirectToAction("Perfil");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarAvatar(IFormFile? Avatar, bool EliminarAvatar = false)
    {
        if (!User.TryGetUserId(out int userId)) return Forbid();

        var user = await _repo.ObtenerPorId(userId);
        if (user == null) return NotFound();

        string? avatarAnterior = user.avatar_path;

        if (EliminarAvatar)
        {
            user.avatar_path = "/uploads/avatars/default.jpg";
            ImagenHelper.Borrar(avatarAnterior, _env.WebRootPath, "default.jpg");
        }
        else if (Avatar != null)
        {
            try
            {
                user.avatar_path = await ImagenHelper.GuardarAsync(Avatar, _env.WebRootPath, "avatars");
                ImagenHelper.Borrar(avatarAnterior, _env.WebRootPath, "default.jpg");
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("Perfil");
            }
        }
        else
        {
            return RedirectToAction("Perfil");
        }

        await _repo.Actualizar(user);
        TempData["Success"] = "Avatar actualizado correctamente.";
        return RedirectToAction("Perfil");
    }

    [Authorize(Roles = "Administrador")]
    [HttpGet]
    public async Task<IActionResult> BuscarEmpleados(string? term)
    {
        var query = _empleadoRepo.Query()
            .AsNoTracking()
            .Where(e => e.UsuarioId == null);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim().ToLower();
            query = query.Where(e => e.Nombre.ToLower().Contains(t) || e.Apellido.ToLower().Contains(t));
        }

        var empleado = await query
            .OrderBy(e => e.Nombre)
            .ThenBy(e => e.Apellido)
            .Take(20)
            .Select(e => new
            {
                id = e.Id,
                text = e.Nombre + " " + e.Apellido
            }).ToListAsync();

        return Json(new { results = empleado });
    }

}


