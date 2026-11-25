using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.ViewModels;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly IOrdenTrabajoRepositorio _ordenTrabajoRepositorio;
        private readonly IEmpleadoRepositorio _empleadoRepositorio;

        public HomeController(IOrdenTrabajoRepositorio IOrdenTrabajoRepositorio, IEmpleadoRepositorio IEmpleadoRepositorio)
        {
            _ordenTrabajoRepositorio = IOrdenTrabajoRepositorio;
            _empleadoRepositorio = IEmpleadoRepositorio;
        }

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Administrador"))
            {
                // Dashboard de Admin
                ViewBag.OrdenesPendientes = await _ordenTrabajoRepositorio.GetCountByEstadoAsync(EstadoOrden.Pendiente);
                ViewBag.OrdenesEnReparacion = await _ordenTrabajoRepositorio.GetCountByEstadoAsync(EstadoOrden.EnReparacion);
                
                var finalizadas = await _ordenTrabajoRepositorio.GetCountByEstadoAsync(EstadoOrden.Finalizada);
                var entregadas = await _ordenTrabajoRepositorio.GetCountByEstadoAsync(EstadoOrden.Entregada);
                ViewBag.OrdenesFinalizadas = finalizadas + entregadas;
                
                ViewBag.StockCritico = await _ordenTrabajoRepositorio.GetStockCriticoCountAsync(); 
                //ViewBag.StockCritico = 0; // Valor por defecto si no tienes el método aún

                return View(); // Carga Views/Home/Index.cshtml
            }
            else if (User.IsInRole("Empleado"))
            {
                // Dashboard de Empleado
                var claimId = User.FindFirst("Id");
                if (claimId == null || !int.TryParse(claimId.Value, out int usuarioId))
                {
                    return RedirectToAction("Login", "Usuario");
                }

                var empleado = await _empleadoRepositorio.GetByUsuarioIdAsync(usuarioId);
                if (empleado == null) return BadRequest("Empleado no encontrado vinculado a este usuario.");

                ViewBag.MisOTsPendientes = await _ordenTrabajoRepositorio.GetCountByEmpleadoAndEstadoAsync(empleado.Id, EstadoOrden.Pendiente);
                ViewBag.MisOTsEnCurso = await _ordenTrabajoRepositorio.GetCountByEmpleadoAndEstadoAsync(empleado.Id, EstadoOrden.EnReparacion);
                ViewBag.MisOTsFinalizadas = await _ordenTrabajoRepositorio.GetCountByEmpleadoAndEstadoAsync(empleado.Id, EstadoOrden.Finalizada)
                                          + await _ordenTrabajoRepositorio.GetCountByEmpleadoAndEstadoAsync(empleado.Id, EstadoOrden.Entregada);

                return View("IndexEmpleado", empleado); 
            }

            return RedirectToAction("Login", "Usuario");
        }

        public IActionResult Restringido()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

