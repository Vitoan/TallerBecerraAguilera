using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Helpers;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using TallerBecerraAguilera.Hubs;

namespace TallerBecerraAguilera.Controllers
{
    public class OrdenTrabajoController : Controller
    {
        private readonly IOrdenTrabajoRepositorio _otRepositorio;
        private readonly IHubContext<TallerHub>? _hubContext;

        public OrdenTrabajoController(IOrdenTrabajoRepositorio otRepositorio, IHubContext<TallerHub>? hubContext = null)
        {
            _otRepositorio = otRepositorio;
            _hubContext = hubContext;
        }

        // ===========================
        // CRUD ACTIONS
        // ===========================
        
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Index(
            int pageNumber = 1,
            EstadoOrden? estado = null,
            string? patente = null,
            string? empleado = null,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null)
        {
            int pageSize = 5;

            var query = _otRepositorio.Query();

            // ESTADO
            if (estado.HasValue)
            {
                query = query.Where(o => o.Estado == estado.Value);
            }

            // PATENTE
            if (!string.IsNullOrWhiteSpace(patente))
            {
                var pat = patente.Trim().ToLower();
                query = query.Where(o =>
                    o.Vehiculo != null &&
                    o.Vehiculo.patente.ToLower().Contains(pat));
            }

            // EMPLEADO (nombre o apellido, case-insensitive)
            if (!string.IsNullOrWhiteSpace(empleado))
            {
                var emp = empleado.Trim().ToLower();
                query = query.Where(o =>
                    o.Empleado != null &&
                    (
                        o.Empleado.Nombre.ToLower().Contains(emp) ||
                        o.Empleado.Apellido.ToLower().Contains(emp)
                    ));
            }

            // FECHA DESDE
            if (fechaDesde.HasValue)
            {
                query = query.Where(o => o.FechaIngreso.Date >= fechaDesde.Value.Date);
            }

            // FECHA HASTA
            if (fechaHasta.HasValue)
            {
                query = query.Where(o => o.FechaIngreso.Date <= fechaHasta.Value.Date);
            }

            // ORDEN
            query = query.OrderByDescending(o => o.FechaIngreso);

            // PAGINADO
            var paginated = await PaginatedList<OrdenTrabajo>
                .CreateAsync(query, pageNumber, pageSize);

            // VIEWBAGS
            ViewBag.EstadoSeleccionado = estado;
            ViewBag.Patente = patente;
            ViewBag.Empleado = empleado;
            ViewBag.FechaDesde = fechaDesde?.ToString("yyyy-MM-dd");
            ViewBag.FechaHasta = fechaHasta?.ToString("yyyy-MM-dd");

            return View(paginated);
        }


        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var ot = await _otRepositorio.GetByIdAsync(id.Value);
            if (ot == null) return NotFound();

            if (!User.IsInRole("Administrador"))
            {
                if (!User.TryGetUserId(out int usuarioId))
                    return Forbid();

                var empleado = await _otRepositorio.GetEmpleadoByUserIdAsync(usuarioId);
                if (empleado == null || ot.EmpleadoId != empleado.Id)
                    return Forbid();
            }

            return View(ot);
        }
        
        [Authorize(Roles = "Administrador")]
        public IActionResult Create()
        {
            var ot = new OrdenTrabajo { 
                FechaIngreso = DateTime.Today,
                Estado = EstadoOrden.Pendiente 
            };
            return View(ot);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("VehiculoId,EmpleadoId,DescripcionFalla,FechaIngreso,FechaEstimadaEntrega,Estado,HorasEstimadas")] OrdenTrabajo ot)
        {
            if (ModelState.IsValid)
            {
                await _otRepositorio.AddAsync(ot);
                TempData["Mensaje"] = $"Orden de Trabajo #{ot.Id} creada exitosamente.";
                return RedirectToAction(nameof(Index));
            }
            
            return View(ot);
        }
        
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var ot = await _otRepositorio.GetByIdAsync(id.Value);
            if (ot == null) return NotFound();
            
            return View(ot);
        }
        
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        // Incluimos Created_at para mantener la fecha de creación original
        public async Task<IActionResult> Edit(int id, [Bind("Id,VehiculoId,EmpleadoId,DescripcionFalla,FechaIngreso,FechaEstimadaEntrega,Estado,HorasEstimadas,Created_at")] OrdenTrabajo ot)
        {
            if (id != ot.Id) return NotFound();
            
            if (ModelState.IsValid)
            {
                try
                {
                    await _otRepositorio.UpdateAsync(ot);
                    TempData["Mensaje"] = $"Orden de Trabajo #{ot.Id} actualizada exitosamente.";
                }
                catch (DbUpdateConcurrencyException) 
                {
                    if (await _otRepositorio.ExistsAsync(ot.Id) == false)
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            
            return View(ot);
        }
        
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var ot = await _otRepositorio.GetByIdAsync(id.Value);
            if (ot == null) return NotFound();
            return View(ot);
        }
        
        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var (ok, mensaje) = await _otRepositorio.DeleteAsync(id);
            TempData[ok ? "Mensaje" : "Error"] = mensaje;
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Empleado")]
        public async Task<IActionResult> MisOTs(int? pageNumber)
        {
            int pageSize = 5;

            if (!User.TryGetUserId(out int usuarioId))
                return Forbid();

            var empleado = await _otRepositorio.GetEmpleadoByUserIdAsync(usuarioId);

            if (empleado == null)
                return View(PaginatedList<OrdenTrabajo>.CreateEmpty(pageSize));

            var ots = await _otRepositorio.GetByEmpleadoPaginatedAsync(empleado.Id, pageNumber ?? 1, pageSize);

            return View(ots);
        }

        private static bool EsTransicionValida(EstadoOrden actual, EstadoOrden destino) => (actual, destino) switch
        {
            (EstadoOrden.Pendiente, EstadoOrden.EnReparacion) => true,
            (EstadoOrden.EnReparacion, EstadoOrden.Finalizada) => true,
            (EstadoOrden.Finalizada, EstadoOrden.Entregada) => true,
            _ => false
        };

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Empleado")]
        public async Task<IActionResult> CambiarEstado(int id, int nuevoEstado)
        {
            var ot = await _otRepositorio.GetByIdAsync(id);
            if (ot == null) return NotFound();

            if (!User.TryGetUserId(out int usuarioId)) return Forbid();

            var empleado = await _otRepositorio.GetEmpleadoByUserIdAsync(usuarioId);
            if (empleado == null) return Forbid();

            if (ot.EmpleadoId != empleado.Id)
                return Forbid();

            if (!Enum.IsDefined(typeof(EstadoOrden), nuevoEstado))
                return BadRequest("Estado inválido.");

            var estadoDestino = (EstadoOrden)nuevoEstado;
            if (!EsTransicionValida(ot.Estado, estadoDestino))
            {
                TempData["Error"] = $"Transición no permitida para OT #{ot.Id}: de {ot.Estado} a {estadoDestino}.";
                return RedirectToAction(nameof(MisOTs));
            }

            ot.Estado = estadoDestino;
            await _otRepositorio.UpdateAsync(ot);

            if (_hubContext != null)
            {
                var estadoTexto = ot.Estado == EstadoOrden.EnReparacion ? "En Reparación" : ot.Estado.ToString();
                await _hubContext.Clients.Group(TallerHub.GrupoAdministradores).SendAsync("OtActualizada", new
                {
                    otId = ot.Id,
                    patente = ot.Vehiculo?.patente ?? "",
                    estado = estadoTexto,
                    empleado = empleado.NombreCompleto
                });
            }

            TempData["Mensaje"] = $"Estado de OT #{ot.Id} actualizado a {ot.Estado}";
            return RedirectToAction(nameof(MisOTs));
        }

        [HttpGet]
        public async Task<IActionResult> BuscarVehiculos(string? term)
        {
            var vehiculos = await _otRepositorio.BuscarVehiculosAsync(term);
            var results = vehiculos
                .Select(v => new { id = v.id, text = $"{v.patente} - {v.Cliente?.Nombre} {v.Cliente?.Apellido}" })
                .ToList();
            return Json(new { results });
        }

        [HttpGet]
        public async Task<IActionResult> BuscarEmpleados(string? term)
        {
            var empleados = await _otRepositorio.BuscarEmpleadosAsync(term);
            var results = empleados
                .Select(e => new { id = e.Id, text = $"{e.Nombre} {e.Apellido}" })
                .ToList();
            return Json(new { results });
        }
    }
}

