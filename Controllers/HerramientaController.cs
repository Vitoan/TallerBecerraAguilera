using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Helpers;
using Microsoft.AspNetCore.Authorization;


namespace TallerBecerraAguilera.Controllers
{
    public class HerramientaController : Controller
    {
        private readonly IHerramientaRepositorio _repo;
        private readonly IImagenHerramientaRepositorio _imgRepo;

        public HerramientaController(IHerramientaRepositorio repo, IImagenHerramientaRepositorio imgRepo)
        {
            _repo = repo;
            _imgRepo = imgRepo;
        }

        public async Task<IActionResult> Index(EstadoHerramienta? estado, int pageNumber = 1)
        {
            int pageSize = 10;

            var query = _repo.Query().AsQueryable();

            if (estado.HasValue)
            {
                query = query.Where(h => h.Estado == estado.Value);
            }

            query = query.Include(h => h.Imagenes);

            query = query.OrderBy(h => h.Nombre);

            var paginated = await PaginatedList<Herramienta>.CreateAsync(query, pageNumber, pageSize);

            ViewBag.EstadoSeleccionado = estado;
            return View(paginated);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Create()
        {
            ViewBag.Estados = new SelectList(Enum.GetValues(typeof(EstadoHerramienta)));
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Herramienta herramienta)
        {
            if (ModelState.IsValid)
            {
                herramienta.Created_at = DateTime.Now;
                herramienta.Updated_at = DateTime.Now;

                await _repo.AddAsync(herramienta);
                TempData["success"] = "Herramienta creada correctamente.";

                // Redirige directo a subir imágenes
                return RedirectToAction("Index", "ImagenHerramienta", new { herramientaId = herramienta.Id });
            }

            ViewBag.Estados = new SelectList(Enum.GetValues(typeof(EstadoHerramienta)));
            return View(herramienta);
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int id)
        {
            var herramienta = await _repo.GetByIdAsync(id);
            if (herramienta == null)
                return NotFound();

            ViewBag.Estados = new SelectList(Enum.GetValues(typeof(EstadoHerramienta)), herramienta.Estado);
            return View(herramienta);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("Id,Codigo,Nombre,Estado,Ubicacion")] Herramienta herramienta)
        {
            if (ModelState.IsValid)
            {
                var existente = await _repo.GetByIdAsync(herramienta.Id);
                if (existente == null)
                    return NotFound();

                existente.Codigo = herramienta.Codigo;
                existente.Nombre = herramienta.Nombre;
                existente.Estado = herramienta.Estado;
                existente.Ubicacion = herramienta.Ubicacion;
                existente.Updated_at = DateTime.Now;

                await _repo.UpdateAsync(existente);
                TempData["success"] = "Herramienta actualizada correctamente.";

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Estados = new SelectList(Enum.GetValues(typeof(EstadoHerramienta)), herramienta.Estado);
            return View(herramienta);
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(int id)
        {
            var herramienta = await _repo.GetByIdAsync(id);
            if (herramienta == null)
                return NotFound();

            return View(herramienta);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Capturar rutas antes de eliminar la herramienta (evita huérfanos si hay ON DELETE CASCADE)
            var imagenes = await _imgRepo.ObtenerPorHerramientaAsync(id);

            var resultado = await _repo.DeleteAsync(id);

            if (resultado.ok)
            {
                _imgRepo.BorrarArchivosFisicos(imagenes);

                TempData["success"] = resultado.mensaje;
                return RedirectToAction(nameof(Index));
            }
            else
            {
                TempData["error"] = resultado.mensaje;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }
    }
}


