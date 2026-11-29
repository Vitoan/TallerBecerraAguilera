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

    [Authorize(Roles = "Administrador")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Usuario model, string password_hash, int? EmpleadoId)
    {
        if (string.IsNullOrWhiteSpace(password_hash))
        {
            ModelState.AddModelError("password_hash", "La contraseña es obligatoria.");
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
    public async Task<IActionResult> Edit(Usuario model, int? EmpleadoId)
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

        if (string.IsNullOrWhiteSpace(nuevaClave))
        {
            ModelState.AddModelError("nuevaClave", "La nueva contraseña es obligatoria.");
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

    private bool TryGetCurrentUserId(out int userId)
    {
        return int.TryParse(User.FindFirst("Id")?.Value, out userId);
    }

    [Authorize]
    public async Task<IActionResult> Perfil()
    {
        if (!TryGetCurrentUserId(out int id)) return Forbid();
        var user = await _repo.ObtenerPorId(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarDatosPersonales(string email)
    {
        if (!TryGetCurrentUserId(out int userId)) return Forbid();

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
        if (!TryGetCurrentUserId(out int userId)) return Forbid();

        var user = await _repo.ObtenerPorId(userId);
        if (user == null) return NotFound();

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
        if (!TryGetCurrentUserId(out int userId)) return Forbid();

        var user = await _repo.ObtenerPorId(userId);
        if (user == null) return NotFound();

        string uploadPath = Path.Combine(_env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(uploadPath);

        string? avatarAnterior = user.avatar_path;

        if (EliminarAvatar)
        {
            user.avatar_path = "/uploads/avatars/default.jpg";
            BorrarAvatarAnterior(avatarAnterior);
        }
        else if (Avatar != null)
        {
            const long maxBytes = 5 * 1024 * 1024;
            var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(Avatar.FileName).ToLowerInvariant();

            if (Avatar.Length <= 0 || Avatar.Length > maxBytes || !extensionesPermitidas.Contains(extension))
            {
                TempData["Error"] = "Solo se permiten imágenes JPG, PNG o WEBP de hasta 5 MB.";
                return RedirectToAction("Perfil");
            }

            string fileName = $"{Guid.NewGuid()}{extension}";
            string filePath = Path.Combine(uploadPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await Avatar.CopyToAsync(stream);
            }

            user.avatar_path = $"/uploads/avatars/{fileName}";
            BorrarAvatarAnterior(avatarAnterior);
        }

        await _repo.Actualizar(user);
        TempData["Success"] = "Avatar actualizado correctamente.";
        return RedirectToAction("Perfil");
    }

    private void BorrarAvatarAnterior(string? avatarPath)
    {
        if (string.IsNullOrWhiteSpace(avatarPath) ||
            avatarPath.EndsWith("default.jpg", StringComparison.OrdinalIgnoreCase))
            return;

        string rutaAnterior = Path.Combine(_env.WebRootPath, avatarPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(rutaAnterior))
            System.IO.File.Delete(rutaAnterior);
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


