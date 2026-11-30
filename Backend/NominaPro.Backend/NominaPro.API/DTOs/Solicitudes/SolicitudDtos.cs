using System.ComponentModel.DataAnnotations;

namespace NominaPro.API.DTOs.Solicitudes
{
    public class ResolucionSolicitudDto
    {
        [MaxLength(500, ErrorMessage = "La observación no puede exceder los 500 caracteres.")]
        public string? Observacion { get; set; }
    }

    public class HistorialEstadoDto
    {
        public string? EstadoAnterior { get; set; }
        public string EstadoNuevo { get; set; } = string.Empty;
        public string UsuarioId { get; set; } = string.Empty;
        public string UsuarioNombre { get; set; } = string.Empty;
        public string? Observacion { get; set; }
        public DateTime Fecha { get; set; }
    }

    // ------------------------------------------------------------------
    // Permisos
    // ------------------------------------------------------------------

    public class CrearPermisoDto
    {
        [Required(ErrorMessage = "El tipo de permiso es obligatorio.")]
        public string TipoPermisoId { get; set; } = string.Empty;

        [Required(ErrorMessage = "La fecha y hora de inicio es obligatoria.")]
        public DateTime FechaHoraInicio { get; set; }

        [Required(ErrorMessage = "La fecha y hora de fin es obligatoria.")]
        public DateTime FechaHoraFin { get; set; }

        [Required(ErrorMessage = "El motivo es obligatorio.")]
        [MinLength(5, ErrorMessage = "El motivo debe tener al menos 5 caracteres.")]
        [MaxLength(500, ErrorMessage = "El motivo no puede exceder los 500 caracteres.")]
        public string Motivo { get; set; } = string.Empty;

        public bool ConGoceSalario { get; set; } = true;
    }

    public class ActualizarPermisoDto : CrearPermisoDto
    {
    }

    public class PermisoFiltroDto
    {
        public string? EmpleadoId { get; set; }
        public DateOnly? FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
        public string? Estado { get; set; }
        public string? TipoPermisoId { get; set; }
        public bool SoloEquipo { get; set; }
    }

    public class PermisoResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string EmpleadoIdentificacion { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public string? EmpleadoFotoBase64 { get; set; }
        public string TipoPermisoId { get; set; } = string.Empty;
        public string TipoPermisoNombre { get; set; } = string.Empty;
        public DateTime FechaHoraInicio { get; set; }
        public DateTime FechaHoraFin { get; set; }
        public double HorasSolicitadas { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public bool ConGoceSalario { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? AprobadorId { get; set; }
        public string? AprobadorNombre { get; set; }
        public string? Observacion { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public List<HistorialEstadoDto> HistorialEstados { get; set; } = new();
    }

    // ------------------------------------------------------------------
    // Vacaciones
    // ------------------------------------------------------------------

    public class CrearVacacionDto
    {
        [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
        public DateOnly FechaInicio { get; set; }

        [Required(ErrorMessage = "La fecha de fin es obligatoria.")]
        public DateOnly FechaFin { get; set; }
    }

    public class ActualizarVacacionDto : CrearVacacionDto
    {
    }

    public class VacacionFiltroDto
    {
        public string? EmpleadoId { get; set; }
        public DateOnly? FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
        public string? Estado { get; set; }
        public bool SoloEquipo { get; set; }
    }

    public class VacacionResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string EmpleadoIdentificacion { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public string? EmpleadoFotoBase64 { get; set; }
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public decimal DiasSolicitados { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string? AprobadorId { get; set; }
        public string? AprobadorNombre { get; set; }
        public string? Observacion { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public List<HistorialEstadoDto> HistorialEstados { get; set; } = new();
    }

    public class SaldoVacacionesDto
    {
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public DateOnly FechaIngreso { get; set; }
        public decimal SemanasLaboradas { get; set; }
        public decimal DiasPor50Semanas { get; set; }
        public decimal DiasAcumulados { get; set; }
        public decimal DiasDisfrutados { get; set; }
        public decimal DiasEnSolicitudesPendientes { get; set; }
        public decimal SaldoDisponible { get; set; }
    }

    public class MovimientoVacacionDto
    {
        public string Id { get; set; } = string.Empty;
        public string EmpleadoId { get; set; } = string.Empty;
        public string TipoMovimiento { get; set; } = string.Empty;
        public decimal Dias { get; set; }
        public DateTime Fecha { get; set; }
        public string? SolicitudId { get; set; }
        public string? Descripcion { get; set; }
    }

    // ------------------------------------------------------------------
    // Horas Extras
    // ------------------------------------------------------------------

    public class CrearHoraExtraDto
    {
        [Required(ErrorMessage = "La fecha es obligatoria.")]
        public DateOnly Fecha { get; set; }

        [Required(ErrorMessage = "La hora de inicio es obligatoria.")]
        public string HoraInicio { get; set; } = string.Empty;

        [Required(ErrorMessage = "La hora de fin es obligatoria.")]
        public string HoraFin { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de hora extra es obligatorio.")]
        public string TipoHoraExtraId { get; set; } = string.Empty;

        [Required(ErrorMessage = "La justificación es obligatoria.")]
        [MinLength(5, ErrorMessage = "La justificación debe tener al menos 5 caracteres.")]
        [MaxLength(500, ErrorMessage = "La justificación no puede exceder los 500 caracteres.")]
        public string Justificacion { get; set; } = string.Empty;
    }

    public class ActualizarHoraExtraDto : CrearHoraExtraDto
    {
    }

    public class HoraExtraFiltroDto
    {
        public string? EmpleadoId { get; set; }
        public string? DepartamentoId { get; set; }
        public DateOnly? FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
        public string? Estado { get; set; }
        public string? TipoHoraExtraId { get; set; }
        public bool SoloEquipo { get; set; }
    }

    public class HoraExtraResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string EmpleadoIdentificacion { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public string? EmpleadoFotoBase64 { get; set; }
        public DateOnly Fecha { get; set; }
        public string HoraInicio { get; set; } = string.Empty;
        public string HoraFin { get; set; } = string.Empty;
        public string TipoHoraExtraId { get; set; } = string.Empty;
        public string TipoHoraExtraNombre { get; set; } = string.Empty;
        public decimal Recargo { get; set; }
        public string Justificacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? AprobadorId { get; set; }
        public string? AprobadorNombre { get; set; }
        public string? Observacion { get; set; }
        public decimal HorasValidadas { get; set; }
        public decimal MontoCalculado { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public List<HistorialEstadoDto> HistorialEstados { get; set; } = new();
    }

    public class ReporteHoraExtraEmpleadoDto
    {
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public int CantidadSolicitudes { get; set; }
        public int Aprobadas { get; set; }
        public int Pendientes { get; set; }
        public int Rechazadas { get; set; }
        public decimal TotalHorasValidadas { get; set; }
        public decimal TotalMontoAprobado { get; set; }
    }

    public class ReporteHorasExtrasDto
    {
        public DateOnly Desde { get; set; }
        public DateOnly Hasta { get; set; }
        public int TotalSolicitudes { get; set; }
        public decimal TotalHoras { get; set; }
        public decimal TotalMonto { get; set; }
        public List<ReporteHoraExtraEmpleadoDto> PorEmpleado { get; set; } = new();
    }

    // ------------------------------------------------------------------
    // Contrato de consulta entre módulos (Asistencia / Planilla)
    // ------------------------------------------------------------------

    public class DiaJustificadoDto
    {
        public string EmpleadoId { get; set; } = string.Empty;
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public string Origen { get; set; } = string.Empty; // "Permiso" | "Vacacion"
        public bool ConGoceSalario { get; set; }
    }
}
