using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios.Interfaces;

namespace TallerBecerraAguilera.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RepuestosApiController : ControllerBase
    {
        private readonly IRepuestoRepositorio _repo;

        public RepuestosApiController(IRepuestoRepositorio repo)
        {
            _repo = repo;
        }

        [HttpGet("stock")]
        public async Task<IActionResult> GetStock([FromQuery] int? page = null, [FromQuery] int pageSize = 50)
        {
            IQueryable<Repuesto> query = _repo.Query()
                .AsNoTracking()
                .OrderBy(r => r.codigo);

            if (page.HasValue)
            {
                var p = page.Value < 1 ? 1 : page.Value;
                var ps = Math.Clamp(pageSize, 1, 200);
                query = query.Skip((p - 1) * ps).Take(ps);
            }

            var resultado = await query.Select(r => new
            {
                Id = r.id,
                Codigo = r.codigo,
                Descripcion = r.descripcion,
                Stock = r.cantidadStock,
                Precio = r.precioUnitario,
                Proveedor = r.Proveedor != null ? r.Proveedor.Nombre : "Sin proveedor"
            }).ToListAsync();

            return Ok(resultado);
        }

        [HttpGet("test")]
        [AllowAnonymous]
        public IActionResult Test()
        {
            return Ok("API Repuesto funcionando");
        }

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

        public sealed record CreateRepuestoRequest(
            [Required, StringLength(50)] string Codigo,
            [Required, StringLength(200)] string Descripcion,
            [Range(0, 100000000)] decimal PrecioUnitario,
            [Range(0, int.MaxValue)] int CantidadStock,
            [Range(0, int.MaxValue)] int StockMinimo = 0,
            int? ProveedorId = null);

        [HttpPost]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Administrador")]
        public async Task<IActionResult> Create([FromBody] CreateRepuestoRequest request)
        {
            var repuesto = new Repuesto
            {
                codigo = request.Codigo.Trim(),
                descripcion = request.Descripcion.Trim(),
                precioUnitario = request.PrecioUnitario,
                cantidadStock = request.CantidadStock,
                stockMinimo = request.StockMinimo,
                proveedorId = request.ProveedorId,
                created_at = DateTime.Now,
                updated_at = DateTime.Now
            };

            await _repo.AddAsync(repuesto);

            return CreatedAtAction(nameof(GetById), new { id = repuesto.id }, new
            {
                repuesto.id,
                repuesto.codigo,
                repuesto.descripcion
            });
        }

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


