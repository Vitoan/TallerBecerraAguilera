using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TallerBecerraAguilera.Models
{
    public class OtHerramienta
    {
        [Key]
        public int id { get; set; }

        public int ot_id { get; set; }
        public int herramienta_id { get; set; }
        public int empleado_id { get; set; }

        public DateTime fecha_prestamo { get; set; } = DateTime.Now;
        public DateTime? fecha_devolucion { get; set; }

        [ForeignKey(nameof(ot_id))]
        public OrdenTrabajo? OrdenTrabajo { get; set; }

        [ForeignKey(nameof(herramienta_id))]
        public Herramienta? Herramienta { get; set; }

        [ForeignKey(nameof(empleado_id))]
        public Empleado? Empleado { get; set; }
    }
}
