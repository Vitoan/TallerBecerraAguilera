using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Helpers;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using Microsoft.AspNetCore.Authorization;

namespace TallerBecerraAguilera.Controllers
{
    public class RepuestoController : Controller
    {
        private readonly IRepuestoRepositorio _repo;
        private readonly IProveedorRepositorio _proveedorRepo;

        public RepuestoController(IRepuestoRepositorio repo, IProveedorRepositorio proveedorRepo)
        {
            _repo = repo;
            _proveedorRepo = proveedorRepo;
        }

        public async Task<IActionResult> Index(int pageNumber = 1, string stock = "")
        {
            int pageSize = 10;

            var query = _repo.Query();

            if (stock == "con")
            {
                query = query.Where(r => r.cantidadStock > 0 && r.cantidadStock > r.stockMinimo);
            }
            else if (stock == "sin")
            {
                query = query.Where(r => r.cantidadStock <= 0);
            }
            else if (stock == "bajo")
            {
                query = query.Where(r => r.cantidadStock <= r.stockMinimo && r.cantidadStock > 0 && r.stockMinimo > 0);
            }

            query = query.OrderBy(r => r.codigo);

            var paginated = await PaginatedList<Repuesto>
               .CreateAsync(query, pageNumber, pageSize);

            ViewBag.StockSeleccionado = stock;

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
        public async Task<IActionResult> Create(Repuesto repuesto)
        {
            if (!ModelState.IsValid)
            {
                return View(repuesto);
            }

            await _repo.AddAsync(repuesto);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int id)
        {
            var repuesto = await _repo.GetByIdAsync(id);
            if (repuesto == null) return NotFound();
            return View(repuesto);
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Repuesto repuesto)
        {
            if (!ModelState.IsValid)
            {
                return View(repuesto);
            }

            await _repo.UpdateAsync(repuesto);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(int id)
        {
            var repuesto = await _repo.GetByIdAsync(id);
            if (repuesto == null) return NotFound();
            return View(repuesto);
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _repo.DeleteAsync(id);
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }


        
        [HttpGet]
        public async Task<IActionResult> BuscarProveedores(string? term)
        {
            var query = _proveedorRepo.Query().AsNoTracking();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var t = term.Trim().ToLower();
                query = query.Where(p => p.Nombre.ToLower().Contains(t));
            }

            var proveedor = await query
                .OrderBy(p => p.Nombre)
                .Take(20)
                .Select(p => new {
                    id = p.Id,
                    text = p.Nombre
                }).ToListAsync();

            return Json(new { results = proveedor });
        }
    }
}


