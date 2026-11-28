using System.ComponentModel.DataAnnotations;
using NominaPro.API.Entities;

namespace NominaPro.API.DTOs.Empleados
{
    public class CreateEmpleadoDto
    {
        [Required(ErrorMessage = "La identificación es obligatoria.")]
        public string Identificacion { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre completo es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El departamento es obligatorio.")]
        public string DepartamentoId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El puesto es obligatorio.")]
        public string Puesto { get; set; } = string.Empty;

        public string? JefaturaId { get; set; }

        [Required(ErrorMessage = "La fecha de ingreso es obligatoria.")]
        public DateTime FechaIngreso { get; set; }

        [Range(1, 999999999, ErrorMessage = "El salario base debe ser mayor a 0.")]
        public decimal SalarioBase { get; set; }

        [Required]
        public string TipoJornada { get; set; } = "Tiempo Completo";

        [Required]
        public HorarioEmpleado Horario { get; set; } = new();

        public string? FotoBase64 { get; set; }
    }

    public class UpdateEmpleadoDto : CreateEmpleadoDto
    {
        public bool Activo { get; set; } = true;
    }

    public class EmpleadoResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public string Puesto { get; set; } = string.Empty;
        public string? JefaturaId { get; set; }
        public string? JefaturaNombre { get; set; }
        public DateTime FechaIngreso { get; set; }
        public decimal SalarioBase { get; set; }
        public string TipoJornada { get; set; } = string.Empty;
        public HorarioEmpleado Horario { get; set; } = new();
        public string? FotoBase64 { get; set; }
        public bool Activo { get; set; }
    }
}