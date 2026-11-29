using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NominaPro.API.Entities
{
    public static class TiposMarca
    {
        public const string Entrada = "Entrada";
        public const string Salida = "Salida";
    }

    public class MarcaAsistencia
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EmpleadoId { get; set; } = string.Empty;

        [BsonElement("tipoMarca")]
        public string TipoMarca { get; set; } = TiposMarca.Entrada;

        [BsonElement("fechaHora")]
        public DateTime FechaHora { get; set; }
    }

    public class AjusteAsistencia
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("marcaId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string MarcaId { get; set; } = string.Empty;

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string EmpleadoId { get; set; } = string.Empty;

        [BsonElement("fechaHoraAnterior")]
        public DateTime FechaHoraAnterior { get; set; }

        [BsonElement("fechaHoraNueva")]
        public DateTime FechaHoraNueva { get; set; }

        [BsonElement("justificacion")]
        public string Justificacion { get; set; } = string.Empty;

        [BsonElement("modificadoPor")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string ModificadoPor { get; set; } = string.Empty;

        [BsonElement("fechaModificacion")]
        public DateTime FechaModificacion { get; set; }
    }
}
