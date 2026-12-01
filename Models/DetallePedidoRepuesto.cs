using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TallerBecerraAguilera.Models
{
    [PrimaryKey(nameof(pedido_id), nameof(repuesto_id))]
    [Index(nameof(repuesto_id))]
    public class DetallePedidoRepuesto
    {
        [Display(Name = "Pedido")]
        public int pedido_id { get; set; }

        // FK correcta
        [ForeignKey(nameof(pedido_id))]
        public PedidoRepuesto? Pedido { get; set; }

        [Display(Name = "Repuesto")]
        public int repuesto_id { get; set; }

        // FK correcta
        [ForeignKey(nameof(repuesto_id))]
        public Repuesto? Repuesto { get; set; }

        [Required(ErrorMessage = "La cantidad solicitada es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad solicitada debe ser mayor a 0.")]
        [Display(Name = "Cantidad solicitada")]
        public int cantidad_solicitada { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "La cantidad recibida no puede ser negativa.")]
        [Display(Name = "Cantidad recibida")]
        public int cantidad_recibida { get; set; } = 0;

        public override string ToString()
        {
            return $"Pedido {pedido_id} - Rep {repuesto_id}";
        }
    }
}
