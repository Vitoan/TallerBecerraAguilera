using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Services;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class DemoController : Controller
    {
        private const string ConfirmationWord = "RESETEAR";
        private readonly IDemoDataService _demoService;
        private readonly ILogger<DemoController> _logger;

        public DemoController(IDemoDataService demoService, ILogger<DemoController> logger)
        {
            _demoService = demoService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            if (!_demoService.IsDemoModeEnabled)
                return NotFound();

            var summary = await _demoService.GetCurrentSummaryAsync(ct);
            return View(summary);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset(string? confirmacion, CancellationToken ct)
        {
            if (!_demoService.IsDemoModeEnabled)
                return NotFound();

            if (!string.Equals(confirmacion?.Trim(), ConfirmationWord, StringComparison.Ordinal))
            {
                TempData["Error"] = $"Debés escribir exactamente '{ConfirmationWord}' para confirmar el reseteo.";
                return RedirectToAction(nameof(Index));
            }

            var usuario = User?.Identity?.Name ?? "Administrador";
            try
            {
                var summary = await _demoService.ResetAsync(usuario, ct);
                TempData["Mensaje"] = $"Datos de demo reseteados correctamente ({summary.Clientes} clientes, {summary.Vehiculos} vehículos, {summary.OrdenesTrabajo} OTs, {summary.Repuestos} repuestos).";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al ejecutar el reseteo de demo desde MVC por {Usuario}", usuario);
                TempData["Error"] = $"No se pudo completar el reseteo: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
