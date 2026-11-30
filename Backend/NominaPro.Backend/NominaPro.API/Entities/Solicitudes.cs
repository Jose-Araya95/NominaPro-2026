using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NominaPro.API.Entities
{
    public static class EstadosSolicitud
    {
        public const string Pendiente = "Pendiente";
        public const string Aprobada = "Aprobada";
        public const string Rechazada = "Rechazada";
        public const string Cancelada = "Cancelada";

        public static readonly string[] Todos = { Pendiente, Aprobada, Rechazada, Cancelada };
    }

    public static class TiposMovimientoVacacion
    {
        public const string Acumulado = "Acumulado";
        public const string Disfrutado = "Disfrutado";
    }

    public class HistorialEstadoSolicitud
    {
        [BsonElement("estadoAnterior")]
        public string? EstadoAnterior { get; set; }

        [BsonElement("estadoNuevo")]
        public string EstadoNuevo { get; set; } = string.Empty;

        [BsonElement("usuarioId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string UsuarioId { get; set; } = string.Empty;

        [BsonElement("usuarioNombre")]
        public string UsuarioNombre { get; set; } = string.Empty;

        [BsonElement("observacion")]
        public string? Observacion { get; set; }

        [BsonElement("fecha")]
        public DateTime Fecha { get; set; }
    }

    public class SolicitudPermiso
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EmpleadoId { get; set; } = string.Empty;

        [BsonElement("tipoPermisoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string TipoPermisoId { get; set; } = string.Empty;

        [BsonElement("fechaHoraInicio")]
        public DateTime FechaHoraInicio { get; set; }

        [BsonElement("fechaHoraFin")]
        public DateTime FechaHoraFin { get; set; }

        [BsonElement("motivo")]
        public string Motivo { get; set; } = string.Empty;

        [BsonElement("conGoceSalario")]
        public bool ConGoceSalario { get; set; }

        [BsonElement("estado")]
        public string Estado { get; set; } = EstadosSolicitud.Pendiente;

        [BsonElement("aprobadorId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? AprobadorId { get; set; }

        [BsonElement("observacion")]
        public string? Observacion { get; set; }

        [BsonElement("fechaCreacion")]
        public DateTime FechaCreacion { get; set; }

        [BsonElement("fechaResolucion")]
        public DateTime? FechaResolucion { get; set; }

        [BsonElement("historialEstados")]
        public List<HistorialEstadoSolicitud> HistorialEstados { get; set; } = new();
    }

    public class SolicitudVacacion
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EmpleadoId { get; set; } = string.Empty;

        [BsonElement("fechaInicio")]
        public DateTime FechaInicio { get; set; }

        [BsonElement("fechaFin")]
        public DateTime FechaFin { get; set; }

        [BsonElement("diasSolicitados")]
        public decimal DiasSolicitados { get; set; }

        [BsonElement("estado")]
        public string Estado { get; set; } = EstadosSolicitud.Pendiente;

        [BsonElement("aprobadorId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? AprobadorId { get; set; }

        [BsonElement("observacion")]
        public string? Observacion { get; set; }

        [BsonElement("fechaCreacion")]
        public DateTime FechaCreacion { get; set; }

        [BsonElement("fechaResolucion")]
        public DateTime? FechaResolucion { get; set; }

        [BsonElement("historialEstados")]
        public List<HistorialEstadoSolicitud> HistorialEstados { get; set; } = new();
    }

    public class MovimientoVacacion
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EmpleadoId { get; set; } = string.Empty;

        [BsonElement("tipoMovimiento")]
        public string TipoMovimiento { get; set; } = TiposMovimientoVacacion.Disfrutado;

        [BsonElement("dias")]
        public decimal Dias { get; set; }

        [BsonElement("fecha")]
        public DateTime Fecha { get; set; }

        [BsonElement("solicitudId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? SolicitudId { get; set; }

        [BsonElement("descripcion")]
        public string? Descripcion { get; set; }
    }

    public class SolicitudHoraExtra
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EmpleadoId { get; set; } = string.Empty;

        [BsonElement("fecha")]
        public DateTime Fecha { get; set; }

        [BsonElement("horaInicio")]
        public string HoraInicio { get; set; } = string.Empty;

        [BsonElement("horaFin")]
        public string HoraFin { get; set; } = string.Empty;

        [BsonElement("tipoHoraExtraId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string TipoHoraExtraId { get; set; } = string.Empty;

        [BsonElement("justificacion")]
        public string Justificacion { get; set; } = string.Empty;

        [BsonElement("estado")]
        public string Estado { get; set; } = EstadosSolicitud.Pendiente;

        [BsonElement("aprobadorId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? AprobadorId { get; set; }

        [BsonElement("observacion")]
        public string? Observacion { get; set; }

        [BsonElement("horasValidadas")]
        public decimal HorasValidadas { get; set; }

        [BsonElement("montoCalculado")]
        public decimal MontoCalculado { get; set; }

        [BsonElement("fechaCreacion")]
        public DateTime FechaCreacion { get; set; }

        [BsonElement("fechaResolucion")]
        public DateTime? FechaResolucion { get; set; }

        [BsonElement("historialEstados")]
        public List<HistorialEstadoSolicitud> HistorialEstados { get; set; } = new();
    }
}
