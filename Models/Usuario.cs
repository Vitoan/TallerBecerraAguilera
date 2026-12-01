using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace TallerBecerraAguilera.Models
{
    [Index(nameof(email), IsUnique = true)]
    public class Usuario
    {
        [Key]
        [Display(Name = "Código Int.")]
        public int id { get; set; }

        [Required(ErrorMessage = "El correo electrónico es obligatorio."), StringLength(255, ErrorMessage = "El correo no puede superar los 255 caracteres.")]
        [Display(Name = "Correo Electrónico")]
        public string email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria."), StringLength(255)]
        [Display(Name = "Contraseña (Hash)")]
        public string password_hash { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [Display(Name = "Rol")]
        public string rol { get; set; } = "Empleado"; // Valores permitidos: Administrador / Empleado

        [StringLength(500, ErrorMessage = "La ruta del avatar no puede superar los 500 caracteres.")]
        [Display(Name = "Avatar")]
        public string? avatar_path { get; set; } = "/uploads/avatars/default.jpg";

        [Display(Name = "Creado")]
        public DateTime? created_at { get; set; } = DateTime.Now;

        [Display(Name = "Actualizado")]
        public DateTime? updated_at { get; set; } = DateTime.Now;

        public override string ToString()
        {
            return $"{email} - {rol}";
        }
    }
}
