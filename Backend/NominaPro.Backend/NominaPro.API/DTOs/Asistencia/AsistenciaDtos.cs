using System.ComponentModel.DataAnnotations;

namespace NominaPro.API.DTOs.Asistencia
{
    /*
        Filtros comunes para consultas de marcaciones y asistencia.
        Si se envían Mes y Anio, tienen prioridad sobre FechaInicio/FechaFin.
        Las fechas se interpretan como días del calendario de Costa Rica.
    */
    public class AsistenciaFiltroDto
    {
        public string? EmpleadoId { get; set; }
        public string? DepartamentoId { get; set; }
        public DateOnly? FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
        public int? Mes { get; set; }
        public int? Anio { get; set; }

        //Entrada o Salida (opcional).
        public string? TipoMarca { get; set; }
    }

    /*
        Filtros para el historial de ajustes. Las fechas se aplican a la
        fecha en que se realizó el ajuste.
    */
    public class AjusteFiltroDto
    {
        public string? EmpleadoId { get; set; }
        public string? MarcaId { get; set; }
        public DateOnly? FechaInicio { get; set; }
        public DateOnly? FechaFin { get; set; }
        public int? Mes { get; set; }
        public int? Anio { get; set; }
    }

    public class AjustarMarcaDto
    {
        [Required(ErrorMessage = "La nueva fecha y hora es obligatoria.")]
        public DateTime FechaHoraNueva { get; set; }

        [Required(ErrorMessage = "La justificación es obligatoria.")]
        [MinLength(5, ErrorMessage = "La justificación debe tener al menos 5 caracteres.")]
        [MaxLength(500, ErrorMessage = "La justificación no debe superar 500 caracteres.")]
        public string Justificacion { get; set; } = string.Empty;
    }

    public class MarcaAsistenciaDto
    {
        public string Id { get; set; } = string.Empty;
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public string TipoMarca { get; set; } = string.Empty;

        // Fecha y hora en UTC (ISO 8601).
        public DateTime FechaHora { get; set; }

        public bool EsTardia { get; set; }
        public bool EsSalidaAnticipada { get; set; }
        public int MinutosDesviacion { get; set; }
    }

    public class RegistroAsistenciaDto
    {
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;

        // Día del calendario de Costa Rica (yyyy-MM-dd).
        public DateOnly Fecha { get; set; }

        public string DiaSemana { get; set; } = string.Empty;
        public DateTime? HoraEntrada { get; set; }
        public DateTime? HoraSalida { get; set; }
        public string HorarioEntrada { get; set; } = string.Empty;
        public string HorarioSalida { get; set; } = string.Empty;
        public decimal HorasTrabajadas { get; set; }

        // Completa, Incompleta, EnCurso, Ausente, NoLaboral o Feriado.
        public string Estado { get; set; } = string.Empty;

        public bool EsTardia { get; set; }
        public bool EsSalidaAnticipada { get; set; }
        public int MinutosTardia { get; set; }
        public int MinutosSalidaAnticipada { get; set; }
        public string? EntradaId { get; set; }
        public string? SalidaId { get; set; }
        public List<string> Observaciones { get; set; } = new();
    }

    public class ResumenEmpleadoDto
    {
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string DepartamentoId { get; set; } = string.Empty;
        public string DepartamentoNombre { get; set; } = string.Empty;
        public int DiasLaborables { get; set; }
        public int DiasLaborados { get; set; }
        public int Tardias { get; set; }
        public int SalidasAnticipadas { get; set; }
        public int AusenciasJustificadas { get; set; }
        public int AusenciasInjustificadas { get; set; }
        public int JornadasIncompletas { get; set; }
        public decimal HorasTrabajadas { get; set; }
        public decimal HorasOrdinarias { get; set; }
        public decimal HorasExtraEstimadas { get; set; }
        public string NotaClasificacion { get; set; } = string.Empty;
    }

    public class TotalesResumenDto
    {
        public int DiasLaborables { get; set; }
        public int DiasLaborados { get; set; }
        public int Tardias { get; set; }
        public int SalidasAnticipadas { get; set; }
        public int AusenciasJustificadas { get; set; }
        public int AusenciasInjustificadas { get; set; }
        public int JornadasIncompletas { get; set; }
        public decimal HorasTrabajadas { get; set; }
        public decimal HorasOrdinarias { get; set; }
        public decimal HorasExtraEstimadas { get; set; }
    }

    public class ResumenMensualDto
    {
        public int? Mes { get; set; }
        public int? Anio { get; set; }
        public DateOnly Desde { get; set; }
        public DateOnly Hasta { get; set; }
        public List<ResumenEmpleadoDto> Resumenes { get; set; } = new();
        public TotalesResumenDto Totales { get; set; } = new();
        public string NotaClasificacion { get; set; } = string.Empty;
    }

    public class AjusteAsistenciaDto
    {
        public string Id { get; set; } = string.Empty;
        public string MarcaId { get; set; } = string.Empty;
        public string EmpleadoId { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public string TipoMarca { get; set; } = string.Empty;
        public DateTime FechaHoraAnterior { get; set; }
        public DateTime FechaHoraNueva { get; set; }
        public string Justificacion { get; set; } = string.Empty;
        public string ModificadoPor { get; set; } = string.Empty;
        public string ModificadoPorNombre { get; set; } = string.Empty;
        public string ModificadoPorCorreo { get; set; } = string.Empty;
        public DateTime FechaModificacion { get; set; }
    }
}
