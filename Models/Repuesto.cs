using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TallerBecerraAguilera.Models
{
    public class Repuesto
    {
        [Key]
        public int id { get; set; }

        [Required(ErrorMessage = "El código es obligatorio."), StringLength(50, ErrorMessage = "El código no puede superar los 50 caracteres.")]
        [Column("codigo")]
        public string codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria."), StringLength(200, ErrorMessage = "La descripción no puede superar los 200 caracteres.")]
        [Column("descripcion")]
        public string descripcion { get; set; } = string.Empty;

        [Required(ErrorMessage = "El precio unitario es obligatorio.")]
        [Column("precio_unitario", TypeName = "decimal(10,2)")]
        public decimal precioUnitario { get; set; }

        [Column("cantidad_stock")]
        public int cantidadStock { get; set; }

        [Column("stock_minimo")]
        public int stockMinimo { get; set; }

        [Column("proveedor_id")]
        public int? proveedorId { get; set; }

        public Proveedor? Proveedor { get; set; }

        [Column("created_at")]
        public DateTime? created_at { get; set; }

        [Column("updated_at")]
        public DateTime? updated_at { get; set; }
    }
}
