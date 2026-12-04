using System.ComponentModel.DataAnnotations;

namespace NominaPro.API.DTOs.Usuarios
{
    public class CreateUsuarioDto
    {
        [Required(ErrorMessage = "Debe seleccionar un empleado vinculado.")]
        public string EmpleadoId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [RegularExpression("^(Empleado|Jefatura|RRHHNomina)$", ErrorMessage = "Rol inválido. Use: Empleado, Jefatura o RRHHNomina.")]
        public string Rol { get; set; } = "Empleado";
    }

    public class UpdateUsuarioDto
    {
        [Required(ErrorMessage = "Debe seleccionar un empleado vinculado.")]
        public string EmpleadoId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "Formato de correo inválido.")]
        public string Correo { get; set; } = string.Empty;

        // Opcional al editar: si viene vacío o null, se mantiene la contraseña actual
        public string? Password { get; set; }

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [RegularExpression("^(Empleado|Jefatura|RRHHNomina)$", ErrorMessage = "Rol inválido. Use: Empleado, Jefatura o RRHHNomina.")]
        public string Rol { get; set; } = "Empleado";

        public bool Activo { get; set; } = true;
    }

    public class CambiarEstadoUsuarioDto
    {
        public bool Activo { get; set; }
    }

    public class UsuarioResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string? EmpleadoId { get; set; }
        public string EmpleadoNombre { get; set; } = string.Empty;
        public bool EmpleadoActivo { get; set; }
        public string Correo { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public bool Activo { get; set; }
    }
}