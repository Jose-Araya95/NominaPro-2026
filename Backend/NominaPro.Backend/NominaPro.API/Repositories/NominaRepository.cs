using MongoDB.Driver;
using MongoDB.Bson;
using NominaPro.API.Entities;

namespace NominaPro.API.Repositories;

public sealed class NominaRepository(IMongoDatabase db)
{
    public IMongoCollection<Planilla> Planes { get; } = db.GetCollection<Planilla>("planillas");
    public IMongoCollection<DetallePlanilla> Detalles { get; } = db.GetCollection<DetallePlanilla>("detallesPlanilla");
    public IMongoCollection<BoletaPago> Boletas { get; } = db.GetCollection<BoletaPago>("boletasPago");
    public IMongoCollection<Liquidacion> Liquidaciones { get; } = db.GetCollection<Liquidacion>("liquidaciones");

    // Serializa operaciones que comprueban derechos de pago en dos colecciones distintas.
    private readonly IMongoCollection<BsonDocument> control = db.GetCollection<BsonDocument>("controlNomina");
    private static readonly FilterDefinition<BsonDocument> ControlPagos = Builders<BsonDocument>.Filter.Eq("_id", "pagos");

    public async Task PrepararAsync()
    {
        await control.UpdateOneAsync(ControlPagos, Builders<BsonDocument>.Update.SetOnInsert("revision", 0L),
            new UpdateOptions { IsUpsert = true });
        await Planes.Indexes.CreateOneAsync(new CreateIndexModel<Planilla>(Builders<Planilla>.IndexKeys.Ascending(p => p.Quincenas), new() { Unique = true }));
        await Liquidaciones.Indexes.CreateOneAsync(new CreateIndexModel<Liquidacion>(Builders<Liquidacion>.IndexKeys.Ascending(p => p.EmpleadoId), new() { Unique = true }));
        await Boletas.Indexes.CreateOneAsync(new CreateIndexModel<BoletaPago>(Builders<BoletaPago>.IndexKeys.Ascending(b => b.Detalle.EmpleadoId)));
        await Detalles.Indexes.CreateOneAsync(new CreateIndexModel<DetallePlanilla>(Builders<DetallePlanilla>.IndexKeys.Ascending(d => d.PlanillaId)));
    }

    public async Task Transaccion(Func<IClientSessionHandle, Task> operacion)
    {
        using var sesion = await db.Client.StartSessionAsync();
        await sesion.WithTransactionAsync(async (s, ct) =>
        {
            await control.UpdateOneAsync(s, ControlPagos, Builders<BsonDocument>.Update.Inc("revision", 1L), cancellationToken: ct);
            await operacion(s);
            return true;
        });
    }
}
