using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace TallerBecerraAguilera.Models
{
    [Index(nameof(Codigo))]
    [Index(nameof(Estado))]
    public class Herramienta
    {
        [Key]
        [Display(Name = "Código Int.")]
        public int Id { get; set; }

        [Required(ErrorMessage = "El código es obligatorio."), StringLength(50, ErrorMessage = "El código no puede superar los 50 caracteres.")]
        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El estado es obligatorio.")]
        [Display(Name = "Estado")]
        public EstadoHerramienta Estado { get; set; } = EstadoHerramienta.Disponible;

        [StringLength(100, ErrorMessage = "La ubicación no puede superar los 100 caracteres.")]
        [Display(Name = "Ubicación")]
        public string? Ubicacion { get; set; }

        [Display(Name = "Creado")]
        public DateTime? Created_at { get; set; } = DateTime.Now;

        [Display(Name = "Actualizado")]
        public DateTime? Updated_at { get; set; } = DateTime.Now;

        public List<ImagenHerramienta>? Imagenes { get; set; }

        public override string ToString()
        {
            return $"{Nombre} - {Codigo} ({Estado})";
        }
    }

    public enum EstadoHerramienta
    {
        Disponible,
        EnUso,
        EnMantenimiento
    }
}
