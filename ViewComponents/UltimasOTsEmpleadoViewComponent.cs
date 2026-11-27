using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.Repositorios.Interfaces;
using TallerBecerraAguilera.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace TallerBecerraAguilera.ViewComponents
{
    public class UltimasOTsEmpleadoViewComponent : ViewComponent
    {
        private readonly IOrdenTrabajoRepositorio _repo;

        public UltimasOTsEmpleadoViewComponent(IOrdenTrabajoRepositorio repo)
        {
            _repo = repo;
        }

        public async Task<IViewComponentResult> InvokeAsync(int empleadoId)
        {
            var model = await _repo.Query()
                .AsNoTracking()
                .Where(o => o.EmpleadoId == empleadoId)
                .OrderByDescending(o => o.FechaIngreso)
                .Take(5)
                .Select(o => new UltimasOTsViewModel
                {
                    Id = o.Id,
                    DescripcionFalla = o.DescripcionFalla,
                    FechaIngreso = o.FechaIngreso,
                    Estado = o.Estado.ToString(),
                    Patente = o.Vehiculo != null ? $"{o.Vehiculo.marca} {o.Vehiculo.modelo} ({o.Vehiculo.patente})" : "S/P",
                    EmpleadoAsignado = o.Empleado != null ? $"{o.Empleado.Nombre} {o.Empleado.Apellido}" : ""
                })
                .ToListAsync();

            return View(model);
        }
    }
}


