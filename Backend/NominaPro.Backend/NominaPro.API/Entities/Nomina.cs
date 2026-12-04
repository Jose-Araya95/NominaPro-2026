using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;

namespace NominaPro.API.Entities;

public abstract class DocumentoNomina
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    public string Estado { get; set; } = "Borrador";
    public int Revision { get; set; }
    public string CreadoPor { get; set; } = "";
    public string? AprobadoPor { get; set; }
    public string? PagadoPor { get; set; }
}

public sealed class Planilla : DocumentoNomina
{
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
    public string Frecuencia { get; set; } = "";
    [JsonIgnore] public string[] Quincenas { get; set; } = [];
}

public sealed record Rubro(string Concepto, decimal Monto, bool Deduccion = false);

public sealed class DetallePlanilla
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();
    public string PlanillaId { get; set; } = "";
    public string EmpleadoId { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Departamento { get; set; } = "";
    public string DepartamentoId { get; set; } = "";
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }
    public int DiasVacaciones { get; set; }
    public decimal BaseImponible { get; set; }
    public decimal Renta { get; set; }
    public List<Rubro> Rubros { get; set; } = [];
    public decimal Neto => Rubros.Sum(r => r.Deduccion ? -r.Monto : r.Monto);
}

public sealed class BoletaPago
{
    [BsonId] public string Id { get; set; } = "";
    public DetallePlanilla Detalle { get; set; } = new();
    [JsonIgnore] public string Archivo { get; set; } = "";
}

public sealed class Liquidacion : DocumentoNomina
{
    public string EmpleadoId { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string MotivoId { get; set; } = "";
    public string Motivo { get; set; } = "";
    public DateOnly FechaSalida { get; set; }
    public DateOnly PendienteDesde { get; set; }
    public bool PreavisoTrabajado { get; set; }
    public decimal BrutoAnteriorAlSistema { get; set; }
    public decimal? PromedioDiarioHistorico { get; set; }
    public List<Rubro> Rubros { get; set; } = [];
    public decimal Neto => Rubros.Sum(r => r.Deduccion ? -r.Monto : r.Monto);
    [JsonIgnore] public string? Archivo { get; set; }
}
