using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios;
using TallerBecerraAguilera.Models;

namespace TallerBecerraAguilera.Controllers.Api
{
    // Ruta base:
    // https://localhost:XXXX/api/RepuestosApi
    [Route("api/[controller]")]
    [ApiController]
    // 🔒 Todos los endpoints requieren JWT, excepto los que tengan [AllowAnonymous]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RepuestosApiController : ControllerBase
    {
        private readonly IRepuestoRepositorio _repo;

        public RepuestosApiController(IRepuestoRepositorio repo)
        {
            _repo = repo;
        }

        // -------------------------------------------------------------
        // URL:
        // GET https://localhost:XXXX/api/RepuestosApi/stock
        // Header requerido:
        // Authorization: Bearer <TOKEN>
        // -------------------------------------------------------------
        [HttpGet("stock")]
        public async Task<IActionResult> GetStock()
        {
            var repuesto = await _repo.GetAllAsync();

            var resultado = repuesto.Select(r => new {
                Id = r.id,
                Codigo = r.codigo,
                Descripcion = r.descripcion,
                Stock = r.cantidadStock,
                Precio = r.precioUnitario,
                Proveedor = r.Proveedor?.Nombre ?? "Sin proveedor"
            });

            return Ok(resultado);
        }

        // -------------------------------------------------------------
        // URL:
        // GET https://localhost:XXXX/api/RepuestosApi/test
        // (NO requiere token)
        // -------------------------------------------------------------
        [HttpGet("test")]
        [AllowAnonymous]
        public IActionResult Test()
        {
            return Ok("API Repuesto funcionando");
        }

        // -------------------------------------------------------------
        // URL:
        // GET https://localhost:XXXX/api/RepuestosApi/secure
        // Header requerido:
        // Authorization: Bearer <TOKEN>
        // -------------------------------------------------------------
        [HttpGet("secure")]
        public IActionResult Secure()
        {
            return Ok(new
            {
                Mensaje = "Acceso autorizado con JWT",
                Usuario = User.Claims.FirstOrDefault(c => c.Type.Contains("email"))?.Value,
                Rol = User.Claims.FirstOrDefault(c => c.Type.Contains("role"))?.Value
            });
        }

        // -------------------------------------------------------------
        // URL:
        // GET https://localhost:XXXX/api/RepuestosApi/1
        // (reemplazar 1 por el ID del repuesto)
        // Header requerido:
        // Authorization: Bearer <TOKEN>
        // -------------------------------------------------------------
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var r = await _repo.GetByIdAsync(id);
            if (r == null)
                return NotFound();

            return Ok(new
            {
                r.id,
                r.codigo,
                r.descripcion,
                Stock = r.cantidadStock,
                Precio = r.precioUnitario
            });
        }

        // -------------------------------------------------------------
        // URL:
        // GET https://localhost:XXXX/api/RepuestosApi/stock-bajo
        // GET https://localhost:XXXX/api/RepuestosApi/stock-bajo?limite=3
        // Header requerido:
        // Authorization: Bearer <TOKEN>
        // -------------------------------------------------------------
        [HttpGet("stock-bajo")]
        public async Task<IActionResult> StockBajo([FromQuery] int limite = 5)
        {
            var resultado = await _repo.Query()
                .AsNoTracking()
                .Where(r => r.cantidadStock <= limite)
                .OrderBy(r => r.cantidadStock)
                .Select(r => new
                {
                    r.codigo,
                    r.descripcion,
                    Stock = r.cantidadStock
                })
                .ToListAsync();

            return Ok(resultado);
        }

        // -------------------------------------------------------------
        // URL:
        // POST https://localhost:XXXX/api/RepuestosApi
        // Body (JSON):
        // {
        //   "codigo": "R888",
        //   "descripcion": "Filtro de aire Peugeot",
        //   "cantidadStock": 8,
        //   "precioUnitario": 3900
        // }
        // Header requerido:
        // Authorization: Bearer <TOKEN>
        // -------------------------------------------------------------
        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrador")]
        public async Task<IActionResult> Create([FromBody] Repuesto repuesto)
        {
            if (repuesto == null)
                return BadRequest("Datos inválidos");

            await _repo.AddAsync(repuesto);

            return CreatedAtAction(nameof(GetById), new { id = repuesto.id }, new
            {
                repuesto.id,
                repuesto.codigo,
                repuesto.descripcion
            });
        }

        // -------------------------------------------------------------
        // URL:
        // DELETE https://localhost:XXXX/api/RepuestosApi/5
        // Header requerido:
        // Authorization: Bearer <TOKEN>
        // -------------------------------------------------------------
        [HttpDelete("{id}")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrador")]
        public async Task<IActionResult> Delete(int id)
        {
            var repuesto = await _repo.GetByIdAsync(id);

            if (repuesto == null)
                return NotFound("Repuesto no encontrado");

            try
            {
                await _repo.DeleteAsync(id);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { mensaje = ex.Message });
            }

            return Ok(new
            {
                Mensaje = "Repuesto eliminado correctamente",
                Id = id
            });
        }
    }
}


