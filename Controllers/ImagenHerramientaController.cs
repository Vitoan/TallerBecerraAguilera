using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using Microsoft.AspNetCore.Authorization;

namespace TallerBecerraAguilera.Controllers
{
    public class ImagenHerramientaController : Controller
    {
        private readonly IImagenHerramientaRepositorio _repo;

        public ImagenHerramientaController(IImagenHerramientaRepositorio repo)
        {
            _repo = repo;
        }

        public async Task<IActionResult> Index(int herramientaId)
        {
            var imagenes = await _repo.ObtenerPorHerramientaAsync(herramientaId);
            ViewBag.HerramientaId = herramientaId;
            return View(imagenes);
        }

        // ★★ NUEVO: Pantalla de subida
        [Authorize(Roles = "Administrador")]
        public IActionResult Create(int herramientaId)
        {
            var modelo = new ImagenHerramienta
            {
                HerramientaId = herramientaId
            };
            return View(modelo);
        }

        // ★★ NUEVO: POST del formulario Create
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ImagenHerramienta modelo)
        {
            if (modelo.Archivo == null)
            {
                ModelState.AddModelError("Archivo", "Debe seleccionar una imagen.");
                return View(modelo);
            }

            try
            {
                await _repo.GuardarAsync(modelo);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("Archivo", ex.Message);
                return View(modelo);
            }

            return RedirectToAction("Index", new { herramientaId = modelo.HerramientaId });
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Subir(int herramientaId, IFormFile archivo)
        {
            if (archivo == null)
            {
                TempData["Error"] = "Debe seleccionar una imagen.";
                return RedirectToAction("Index", new { herramientaId });
            }

            await _repo.GuardarAsync(new ImagenHerramienta
            {
                HerramientaId = herramientaId,
                Archivo = archivo
            });

            return RedirectToAction("Index", new { herramientaId });
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id, int herramientaId)
        {
            await _repo.EliminarAsync(id);
            return RedirectToAction("Index", new { herramientaId });
        }
    }
}


