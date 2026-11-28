using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NominaPro.API.Entities
{
    public class TipoPermiso
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [BsonElement("descripcion")]
        public string Descripcion { get; set; } = string.Empty;
    }

    public class TipoHoraExtra
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [BsonElement("recargo")]
        public decimal Recargo { get; set; }
    }

    public class MotivoLiquidacion
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [BsonElement("descripcion")]
        public string Descripcion { get; set; } = string.Empty;
    }

    public class Feriado
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [BsonElement("fecha")]
        public DateTime Fecha { get; set; }
    }

    public class ParametroLey
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("tipo")]
        public string Tipo { get; set; } = string.Empty;

        [BsonElement("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [BsonElement("valor")]
        public decimal Valor { get; set; }

        [BsonElement("limiteInferior")]
        public decimal? LimiteInferior { get; set; }

        [BsonElement("limiteSuperior")]
        public decimal? LimiteSuperior { get; set; }
    }
}