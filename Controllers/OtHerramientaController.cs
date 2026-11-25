using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Authorization;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize]
    public class OtHerramientaController : Controller
    {
        private readonly IOtHerramientaRepositorio _repo;
        private readonly IHerramientaRepositorio _herramientasRepo;
        private readonly IOrdenTrabajoRepositorio _otRepo;

        public OtHerramientaController(
            IOtHerramientaRepositorio repo,
            IHerramientaRepositorio herramientasRepo,
            IOrdenTrabajoRepositorio otRepo)
        {
            _repo = repo;
            _herramientasRepo = herramientasRepo;
            _otRepo = otRepo;
        }

        public async Task<IActionResult> Index(string empleadoFiltro = "")
        {
            if (User.IsInRole("Administrador"))
            {
        // Obtenemos todos los registros
                var query = _repo.Query();

                // Filtrado por empleado si se pasó algo en el input
                if (!string.IsNullOrEmpty(empleadoFiltro))
                {
                    query = query.Where(o =>
                        (o.Empleado != null &&
                        (o.Empleado.Nombre.Contains(empleadoFiltro, StringComparison.OrdinalIgnoreCase) ||
                        o.Empleado.Apellido.Contains(empleadoFiltro, StringComparison.OrdinalIgnoreCase)))
                    );
                }

                var lista = await query
                    .OrderByDescending(x => x.fecha_prestamo)
                    .ToListAsync();

                ViewBag.EmpleadoSeleccionado = empleadoFiltro; // Para mantener el texto en el input

                return View(lista);
            }

            // Si es empleado, solo mostramos sus pedidos sin filtro
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (usuarioIdClaim == null) return Forbid();

            var usuarioId = int.Parse(usuarioIdClaim);

            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            return View(await _repo.ObtenerPorEmpleado(empleado.Id));
        }

        public async Task<IActionResult> Create(int herramientaId)
        {
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (usuarioIdClaim == null) return Forbid();

            var usuarioId = int.Parse(usuarioIdClaim);

            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            var herramienta = await _herramientasRepo.GetByIdAsync(herramientaId);
            if (herramienta == null || herramienta.Estado != EstadoHerramienta.Disponible)
                return NotFound();

            var ots = await _otRepo.ObtenerPorEmpleadoYEstadoAsync(
                empleado.Id,
                EstadoOrden.EnReparacion);


            ViewBag.Herramienta = herramienta;
            ViewBag.OTs = ots ?? new List<OrdenTrabajo>();

            return View(new OtHerramienta
            {
                herramienta_id = herramientaId,
                empleado_id = empleado.Id,
                fecha_prestamo = DateTime.Now
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OtHerramienta modelo)
        {
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (!int.TryParse(usuarioIdClaim, out int usuarioId)) return Forbid();

            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            modelo.empleado_id = empleado.Id;

            var herramienta = await _herramientasRepo.GetByIdAsync(modelo.herramienta_id);
            var ots = await _otRepo.ObtenerPorEmpleadoYEstadoAsync(empleado.Id, EstadoOrden.EnReparacion);

            if (herramienta == null || herramienta.Estado != EstadoHerramienta.Disponible)
                ModelState.AddModelError("", "La herramienta ya no está disponible para préstamo.");

            if (!ots.Any(o => o.Id == modelo.ot_id))
                ModelState.AddModelError("ot_id", "Debe seleccionar una Orden de Trabajo propia en reparación.");

            if (!ModelState.IsValid)
            {
                ViewBag.Herramienta = herramienta;
                ViewBag.OTs = ots;
                return View(modelo);
            }

            modelo.fecha_prestamo = DateTime.Now;

            await _repo.CrearAsync(modelo);

            herramienta!.Estado = EstadoHerramienta.EnUso;
            await _herramientasRepo.UpdateAsync(herramienta);

            return RedirectToAction("Index", "Herramienta");
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _repo.EliminarAsync(id);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> MisHerramientas()
        {
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (usuarioIdClaim == null) return Forbid();

            var usuarioId = int.Parse(usuarioIdClaim);

            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            return View(await _repo.ObtenerPendientesPorEmpleado(empleado.Id)); 
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Devolver(int id)
        {
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (usuarioIdClaim == null) return Forbid();

            var usuarioId = int.Parse(usuarioIdClaim);

            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            bool ok = await _repo.DevolverHerramienta(id, empleado.Id);

            TempData[ok ? "success" : "error"] =
                ok ? "Herramienta devuelta correctamente." : "No podés devolver esta herramienta.";

            return RedirectToAction(nameof(MisHerramientas));
        }
    }
}


