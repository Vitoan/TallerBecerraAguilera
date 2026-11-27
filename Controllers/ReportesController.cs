using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.ViewModels;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class ReportesController : Controller
    {
        private readonly IOrdenTrabajoRepositorio _otRepo;
        private readonly IConfiguration _config;

        public ReportesController(IOrdenTrabajoRepositorio otRepo, IConfiguration config)
        {
            _otRepo = otRepo;
            _config = config;
        }

        public async Task<IActionResult> Index()
        {
            decimal precioHora = _config.GetValue<decimal>("Taller:PrecioHora", 15000m);

            var ordenes = await _otRepo.GetEntregadasDesdeAsync(DateTime.Now.AddMonths(-6));

            var datosIngresos = ordenes
                .GroupBy(o => new { o.FechaIngreso.Year, o.FechaIngreso.Month })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g => new {
                    Etiqueta = $"{g.Key.Month}/{g.Key.Year}",
                    Total = g.Sum(o =>
                        (o.HorasEstimadas ?? 0) * precioHora +
                        o.OtRepuesto.Sum(r => r.cantidad_usada * (r.Repuesto?.precioUnitario ?? 0))
                    )
                })
                .ToList();

            var datosEstados = await _otRepo.GetConteoPorEstadoAsync();

            string NombreEstado(int e) => e switch {
                0 => "Pendiente",
                1 => "En Reparación",
                2 => "Finalizada",
                3 => "Entregada",
                _ => "Desconocido"
            };

            var modelo = new ReportesViewModel
            {
                Meses = datosIngresos.Select(x => x.Etiqueta).ToArray(),
                Totales = datosIngresos.Select(x => x.Total).ToArray(),
                EstadosNombres = datosEstados.Select(x => NombreEstado((int)x.Estado)).ToArray(),
                EstadosCantidades = datosEstados.Select(x => x.Cantidad).ToArray()
            };

            return View(modelo);
        }
    }
}
