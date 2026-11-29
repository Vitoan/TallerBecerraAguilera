using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using Microsoft.AspNetCore.Authorization;
using System.Threading.Tasks;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class ProveedorController : Controller
    {
        private readonly IProveedorRepositorio _repo;

        public ProveedorController(IProveedorRepositorio repo)
        {
            _repo = repo;
        }

        // GET: Index
        public IActionResult Index()
        {
            return View();
        }

        // GET: Listar todos
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var lista = await _repo.GetAllAsync();
            return Json(lista);
        }

        // POST: Agregar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add([FromBody] Proveedor proveedor)
        {
            if (proveedor == null || string.IsNullOrWhiteSpace(proveedor.Nombre))
                return BadRequest("Faltan datos del proveedor");

            var existente = await _repo.GetByNameAsync(proveedor.Nombre);
            if (existente != null)
                return BadRequest("Ya existe un proveedor con ese nombre");

            await _repo.AddAsync(proveedor);
            return Json(proveedor);
        }

        // POST: Editar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update([FromBody] Proveedor proveedor)
        {
            if (proveedor == null || proveedor.Id == 0 || string.IsNullOrWhiteSpace(proveedor.Nombre))
                return BadRequest("Faltan datos del proveedor");

            var existente = await _repo.GetByNameAsync(proveedor.Nombre);
            if (existente != null && existente.Id != proveedor.Id)
                return BadRequest("Ya existe otro proveedor con ese nombre");

            await _repo.UpdateAsync(proveedor); // Repositorio ya hace fetch y update seguro
            return Json(proveedor);
        }

        // POST: Eliminar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromBody] Proveedor proveedor)
        {
            if (proveedor == null || proveedor.Id <= 0)
                return BadRequest("ID de proveedor inválido.");

            try
            {
                await _repo.DeleteAsync(proveedor.Id);
                return Ok();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

    }
}


