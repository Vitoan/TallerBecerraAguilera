using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Services;

namespace TallerBecerraAguilera.Controllers.Api
{
    /// <summary>Respuesta del endpoint de reseteo de datos de demo.</summary>
    public sealed record DemoResetResponse(
        string Mensaje,
        DemoSummary Resumen);

    [Route("api/demo")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrador")]
    public class DemoApiController : ControllerBase
    {
        private readonly IDemoDataService _demoService;
        private readonly ILogger<DemoApiController> _logger;

        public DemoApiController(IDemoDataService demoService, ILogger<DemoApiController> logger)
        {
            _demoService = demoService;
            _logger = logger;
        }

        [HttpPost("reset")]
        public async Task<ActionResult<DemoResetResponse>> Reset(CancellationToken ct)
        {
            if (!_demoService.IsDemoModeEnabled)
                return NotFound();

            var usuario = User?.Identity?.Name
                ?? User?.Claims.FirstOrDefault(c => c.Type.Contains("email"))?.Value
                ?? "Administrador";

            try
            {
                var summary = await _demoService.ResetAsync(usuario, ct);
                return Ok(new DemoResetResponse("Datos de demo reseteados correctamente.", summary));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Reseteo de demo rechazado en API para {Usuario}", usuario);
                return Problem(
                    title: "Reseteo no permitido",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status400BadRequest);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al resetear datos de demo en API para {Usuario}", usuario);
                return Problem(
                    title: "Error al resetear datos de demo",
                    detail: "Ocurrió un error interno y se revirtió la transacción.",
                    statusCode: StatusCodes.Status500InternalServerError);
            }
        }
    }
}
