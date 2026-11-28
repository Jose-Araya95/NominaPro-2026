using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NominaPro.API.Entities
{
    public class HorarioEmpleado
    {
        [BsonElement("horaEntrada")]
        public string HoraEntrada { get; set; } = "08:00";

        [BsonElement("horaSalida")]
        public string HoraSalida { get; set; } = "17:00";

        [BsonElement("diasLaborales")]
        public List<string> DiasLaborales { get; set; } = new() { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes" };
    }

    public class Empleado
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("identificacion")]
        public string Identificacion { get; set; } = string.Empty;

        [BsonElement("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [BsonElement("departamentoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string DepartamentoId { get; set; } = string.Empty;

        [BsonElement("puesto")]
        public string Puesto { get; set; } = string.Empty;

        [BsonElement("jefaturaId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? JefaturaId { get; set; }

        [BsonElement("fechaIngreso")]
        public DateTime FechaIngreso { get; set; }

        [BsonElement("salarioBase")]
        public decimal SalarioBase { get; set; }

        [BsonElement("tipoJornada")]
        public string TipoJornada { get; set; } = "Tiempo Completo";

        [BsonElement("horario")]
        public HorarioEmpleado Horario { get; set; } = new();

        [BsonElement("fotoBase64")]
        public string? FotoBase64 { get; set; }

        [BsonElement("activo")]
        public bool Activo { get; set; } = true;
    }
}