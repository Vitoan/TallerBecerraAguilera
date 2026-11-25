using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;
using TallerBecerraAguilera.Models;
using TallerBecerraAguilera.Repositorios;
using Microsoft.AspNetCore.Authorization;
// NECESARIO para DbUpdateConcurrencyException y otros errores de EF Core.
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Helpers;

namespace TallerBecerraAguilera.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class VehiculoController : Controller
    {
        private readonly IVehiculoRepositorio _vehiculoRepositorio;

        public VehiculoController(IVehiculoRepositorio IVehiculoRepositorio)
        {
            _vehiculoRepositorio = IVehiculoRepositorio;
        }

        // ===========================
        // GET: Vehiculo (Listar)
        // ===========================
        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            int pageSize = 10;

            var query = _vehiculoRepositorio.Query()
                                            .OrderBy(v => v.patente);

            var paginated = await PaginatedList<Vehiculo>.CreateAsync(query, pageNumber, pageSize);

            return View(paginated);
        }

        // ===========================
        // GET: Vehiculo/Details/5
        // ===========================
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var vehiculo = await _vehiculoRepositorio.GetByIdAsync(id.Value);
            if (vehiculo == null) return NotFound();

            return View(vehiculo);
        }

        // GET: Vehiculo/Create
        public IActionResult Create() // Quitamos el async y el Task porque ya no esperamos nada
        { 
            return View();
        }

        // ===========================
        // POST: Vehiculo/Create (Guardar Nuevo)
        // ===========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Vehiculo vehiculo)
        {
            // Poner patente en mayúsculas para consistencia y búsqueda
            vehiculo.patente = vehiculo.patente?.Trim().ToUpperInvariant() ?? string.Empty;

            // 1. Validar unicidad de Patente
            if (!string.IsNullOrEmpty(vehiculo.patente) && await _vehiculoRepositorio.GetByPatenteAsync(vehiculo.patente) != null)
            {
                ModelState.AddModelError("Patente", "La patente ya está registrada en el sistema.");
            }

            if (ModelState.IsValid)
            {
                await _vehiculoRepositorio.AddAsync(vehiculo);
                TempData["Mensaje"] = "Vehículo registrado exitosamente.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateClientesDropDownList(vehiculo.clienteId);
            return View(vehiculo);
        }

        // ===========================
        // GET: Vehiculo/Edit/5 (Mostrar Formulario)
        // ===========================
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var vehiculo = await _vehiculoRepositorio.GetByIdAsync(id.Value);
            if (vehiculo == null) return NotFound();

            return View(vehiculo);
        }

        // ===========================
        // POST: Vehiculo/Edit/5 (Guardar Cambios)
        // ===========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Vehiculo vehiculo)
        {
            if (id != vehiculo.id) return NotFound();

            // Poner patente en mayúsculas para consistencia
            vehiculo.patente = vehiculo.patente?.Trim().ToUpperInvariant() ?? string.Empty;

            if (ModelState.IsValid)
            {
                // 2. Validación de unicidad de patente en la edición
                var existingVehiculo = string.IsNullOrEmpty(vehiculo.patente)
                    ? null
                    : await _vehiculoRepositorio.GetByPatenteAsync(vehiculo.patente);

                // Si existe un vehículo con esa patente Y NO es el vehículo que estamos editando
                if (existingVehiculo != null && existingVehiculo.id != vehiculo.id)
                {
                    ModelState.AddModelError("Patente", "La patente ya está registrada para otro vehículo.");
                    return View(vehiculo);
                }

                try
                {
                    await _vehiculoRepositorio.UpdateAsync(vehiculo);
                    TempData["Mensaje"] = "Vehículo actualizado exitosamente.";
                }
                catch (DbUpdateConcurrencyException) // <--- ERROR CORREGIDO con el 'using'
                {
                    if (await _vehiculoRepositorio.ExistsAsync(vehiculo.id) == false)
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            await PopulateClientesDropDownList(vehiculo.clienteId);
            return View(vehiculo);
        }

        // ===========================
        // GET: Vehiculo/Delete/5 (Confirmación)
        // ===========================
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var vehiculo = await _vehiculoRepositorio.GetByIdAsync(id.Value);
            if (vehiculo == null) return NotFound();

            return View(vehiculo);
        }

        // ===========================
        // POST: Vehiculo/Delete/5 (Eliminar)
        // ===========================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                await _vehiculoRepositorio.DeleteAsync(id);
                TempData["Mensaje"] = "Vehículo eliminado exitosamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }


        // ===========================
        // DROPDOWN DE CLIENTES
        // ===========================
        private async Task PopulateClientesDropDownList(object? selectedCliente = null)
        {
            // Asumiendo que esta función está definida en IVehiculoRepositorio y trae Cliente
            var cliente = await _vehiculoRepositorio.GetAllClientesAsync();
            
            // Usando "Id" y "NombreCompleto" de tu modelo Cliente
            ViewBag.ClienteId = new SelectList(cliente, "Id", "NombreCompleto", selectedCliente);
        }
    }
}

