using Microsoft.AspNetCore.Mvc;
using TallerBecerraAguilera.Repositorios.Interfaces;
using Microsoft.EntityFrameworkCore;
using TallerBecerraAguilera.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace TallerBecerraAguilera.ViewComponents
{
    public class UltimasOTsViewComponent : ViewComponent
    {
        private readonly IOrdenTrabajoRepositorio _repo;

        public UltimasOTsViewComponent(IOrdenTrabajoRepositorio repo)
        {
            _repo = repo;
        }

        public async Task<IViewComponentResult> InvokeAsync(int cantidad = 5)
        {
            var ultimasOts = await _repo.Query()
                .AsNoTracking()
                .OrderByDescending(o => o.FechaIngreso)
                .Take(cantidad)
                .Select(o => new UltimasOTsViewModel
                {
                    Id = o.Id,
                    DescripcionFalla = o.DescripcionFalla,
                    FechaIngreso = o.FechaIngreso,
                    Estado = o.Estado.ToString(),
                    Patente = o.Vehiculo != null ? o.Vehiculo.patente : "S/P",
                    EmpleadoAsignado = o.Empleado != null ? $"{o.Empleado.Nombre} {o.Empleado.Apellido}" : "Sin Asignar"
                })
                .ToListAsync();

            return View(ultimasOts);
        }
    }
}
