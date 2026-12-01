using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TallerBecerraAguilera.Models
{
    [Index(nameof(patente), IsUnique = true)]
    public class Vehiculo
    {
        [Key]
        public int id { get; set; }

        [Required(ErrorMessage = "La patente es obligatoria."), StringLength(10, ErrorMessage = "La patente no puede superar los 10 caracteres.")]
        public string patente { get; set; } = string.Empty;

        [Required(ErrorMessage = "La marca es obligatoria."), StringLength(50, ErrorMessage = "La marca no puede superar los 50 caracteres.")]
        public string marca { get; set; } = string.Empty;

        [Required(ErrorMessage = "El modelo es obligatorio."), StringLength(50, ErrorMessage = "El modelo no puede superar los 50 caracteres.")]
        public string modelo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El año es obligatorio.")]
        [Range(1900, 2100, ErrorMessage = "El año debe estar entre 1900 y 2100.")]
        [Display(Name = "Año")]
        public int anio { get; set; }

        [Required(ErrorMessage = "El tipo de vehículo es obligatorio.")]
        public TipoVehiculo tipo { get; set; }

        public string? observaciones { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un cliente.")]
        [Column("cliente_id")]   // 🔥 ESTE ES EL ARREGLO CLAVE
        public int clienteId { get; set; }

        public Cliente? Cliente { get; set; }

        public DateTime? created_at { get; set; } = DateTime.Now;
        public DateTime? updated_at { get; set; } = DateTime.Now;
    }

    public enum TipoVehiculo
    {
        Auto,
        Camioneta,
        Moto
    }
}
