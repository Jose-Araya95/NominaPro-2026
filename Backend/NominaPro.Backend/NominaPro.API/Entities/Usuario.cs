using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NominaPro.API.Entities
{
    public class Usuario
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("empleadoId")]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? EmpleadoId { get; set; }

        [BsonElement("correo")]
        public string Correo { get; set; } = string.Empty;

        [BsonElement("passwordHash")]
        public string PasswordHash { get; set; } = string.Empty;

        // Roles válidos: "Empleado", "Jefatura", "RRHHNomina"
        [BsonElement("rol")]
        public string Rol { get; set; } = "Empleado";

        [BsonElement("activo")]
        public bool Activo { get; set; } = true;
    }
}