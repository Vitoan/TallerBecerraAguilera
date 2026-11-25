using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;

namespace TallerBecerraAguilera.Controllers
{
    public class DetallePedidoRepuestoController : Controller
    {
        private readonly IDetallePedidoRepuestoRepositorio _repo;
        private readonly IPedidoRepuestoRepositorio _pedidoRepo; // para validar estado
        private readonly IRepuestoRepositorio _repuestoRepo;

        public DetallePedidoRepuestoController(
            IDetallePedidoRepuestoRepositorio repo,
            IPedidoRepuestoRepositorio pedidoRepo,
            IRepuestoRepositorio repuestoRepo)
        {
            _repo = repo;
            _pedidoRepo = pedidoRepo;
            _repuestoRepo = repuestoRepo;
        }

        // GET: Formulario para agregar repuesto al pedido
        public async Task<IActionResult> Create(int pedidoId)
        {
            var modelo = new DetallePedidoRepuesto { pedido_id = pedidoId };

            await CargarRepuestosAsync();

            return View(modelo);
        }

        // POST: Guardar nuevo ítem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DetallePedidoRepuesto item)
        {
            if (!ModelState.IsValid)
            {
                await CargarRepuestosAsync();
                return View(item);
            }

            try
            {
                await _repo.AddAsync(item);
                TempData["Success"] = "Repuesto agregado al pedido correctamente.";
            }
            catch (Exception)
            {
                ModelState.AddModelError("", "Este repuesto ya está en el pedido. Edítalo o elimínalo primero.");
                await CargarRepuestosAsync();
                return View(item);
            }

            return RedirectToAction("Details", "PedidoRepuesto", new { id = item.pedido_id });
        }

        // POST: Eliminar un repuesto del pedido
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int pedidoId, int repuestoId)
        {
            var pedido = await _pedidoRepo.GetByIdAsync(pedidoId);
            if (pedido == null)
                return NotFound();

            if (pedido.Estado != EstadoPedido.Pendiente)
            {
                TempData["Error"] = "No puedes eliminar repuesto de un pedido que ya no está pendiente.";
                return RedirectToAction("Details", "PedidoRepuesto", new { id = pedidoId });
            }

            await _repo.DeleteAsync(pedidoId, repuestoId);

            TempData["Success"] = "Repuesto eliminado del pedido.";

            // Soporte para AJAX
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true });
            }

            return RedirectToAction("Details", "PedidoRepuesto", new { id = pedidoId });
        }

        // Método auxiliar para cargar el dropdown
        private async Task CargarRepuestosAsync()
        {
            var repuesto = await _repuestoRepo.GetAllAsync();

            ViewBag.Repuesto = repuesto
                .Select(r => new SelectListItem
                {
                    Value = r.id.ToString(),
                    Text = r.descripcion ?? "(Sin descripción)"
                })
                .OrderBy(x => x.Text)
                .ToList();
        }

        public async Task<IActionResult> GetRepuestos(string? term)
        {
            var query = _repuestoRepo.Query().AsNoTracking();

            if (!string.IsNullOrWhiteSpace(term))
            {
                var t = term.Trim().ToLower();
                query = query.Where(r =>
                    r.descripcion.ToLower().Contains(t) ||
                    r.codigo.ToLower().Contains(t));
            }

            var filtered = await query
                .OrderBy(r => r.descripcion)
                .Take(20)
                .Select(r => new { id = r.id, text = r.descripcion })
                .ToListAsync();

            return Json(new { results = filtered });
        }
    }
}

