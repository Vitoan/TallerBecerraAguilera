using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TallerBecerraAguilera.Models
{
    [Index(nameof(ot_id), nameof(repuesto_id), IsUnique = true)]
    [Index(nameof(repuesto_id))]
    [Index(nameof(empleado_id))]
    public class OtRepuesto
    {
        [Key]
        public int id { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una orden de trabajo.")]
        public int ot_id { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un repuesto.")]
        public int repuesto_id { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un empleado.")]
        public int empleado_id { get; set; }

        [Required(ErrorMessage = "La cantidad usada es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad usada debe ser mayor a 0.")]
        public int cantidad_usada { get; set; }

        [ForeignKey(nameof(ot_id))]
        public OrdenTrabajo? OrdenTrabajo { get; set; }

        [ForeignKey(nameof(repuesto_id))]
        public Repuesto? Repuesto { get; set; }

        [ForeignKey(nameof(empleado_id))]
        public Empleado? Empleado { get; set; }
    }
}
