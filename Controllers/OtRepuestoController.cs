using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
using System.Threading.Tasks;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize]
    public class OtRepuestoController : Controller
    {
        private readonly IOtRepuestoRepositorio _repo;
        private readonly IRepuestoRepositorio _repuestosRepo;
        private readonly IOrdenTrabajoRepositorio _otRepo;

        public OtRepuestoController(
            IOtRepuestoRepositorio repo,
            IRepuestoRepositorio repuestosRepo,
            IOrdenTrabajoRepositorio otRepo)
        {
            _repo = repo;
            _repuestosRepo = repuestosRepo;
            _otRepo = otRepo;
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            const int pageSize = 10;
            var query = _repo.Query()
                .AsNoTracking()
                .OrderByDescending(x => x.id);

            var paginated = await PaginatedList<OtRepuesto>.CreateAsync(query, pageNumber, pageSize);
            return View(paginated);
        }

        [HttpGet]
        public async Task<IActionResult> Usar(int repuestoId)
        {
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (usuarioIdClaim == null) return Forbid();

            var usuarioId = int.Parse(usuarioIdClaim);

            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            var repuesto = await _repuestosRepo.GetByIdAsync(repuestoId);
            if (repuesto == null)
                return NotFound();

            var ots = await _otRepo.ObtenerPorEmpleadoYEstadoAsync(
                empleado.Id,
                EstadoOrden.EnReparacion);     

            ViewBag.Repuesto = repuesto;
            ViewBag.OTs = ots.Select(o => new SelectListItem
            {
                Value = o.Id.ToString(),
                Text = $"OT #{o.Id}"
            }).ToList();

            return View(new OtRepuesto
            {
                repuesto_id = repuestoId,
                Repuesto = repuesto
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Usar(OtRepuesto modelo)
        {
            var usuarioIdClaim = User.FindFirst("Id")?.Value;
            if (usuarioIdClaim == null) return Forbid();

            var usuarioId = int.Parse(usuarioIdClaim);
            var empleado = await _otRepo.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            var repuesto = await _repuestosRepo.GetByIdAsync(modelo.repuesto_id);
            if (repuesto == null) return NotFound();

            var ots = await _otRepo.ObtenerPorEmpleadoYEstadoAsync(
                empleado.Id,
                EstadoOrden.EnReparacion);

            if (!ots.Any(o => o.Id == modelo.ot_id))
            {
                ModelState.AddModelError("ot_id", "Debe seleccionar una Orden de Trabajo propia en reparación.");
            }

            //Validación de stock CLARA
            if (modelo.cantidad_usada > repuesto.cantidadStock)
            {
                ModelState.AddModelError(
                    "cantidad_usada",
                    "La cantidad solicitada supera el stock disponible."
                );
            }

            if (!ModelState.IsValid)
            {
                ViewBag.OTs = ots.Select(o => new SelectListItem
                {
                    Value = o.Id.ToString(),
                    Text = $"OT #{o.Id}"
                }).ToList();

                modelo.Repuesto = repuesto;
                return View(modelo);
            }

            var (ok, mensaje) = await _repo.UsarRepuestoAsync(
                modelo.ot_id,
                modelo.repuesto_id,
                empleado.Id,
                modelo.cantidad_usada);

            if (!ok)
            {
                ModelState.AddModelError("", mensaje);
                modelo.Repuesto = repuesto;

                ViewBag.OTs = ots.Select(o => new SelectListItem
                {
                    Value = o.Id.ToString(),
                    Text = $"OT #{o.Id}"
                }).ToList();

                return View(modelo);
            }

            TempData["success"] = mensaje;
            return RedirectToAction("Index", "Repuesto");
        }
    }
}


