using MongoDB.Bson;
using MongoDB.Driver;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;

namespace NominaPro.API.Repositories
{
    public class EmpleadoRepository : IEmpleadoRepository
    {
        private readonly IMongoCollection<Empleado> _empleados;

        public EmpleadoRepository(IMongoDatabase database)
        {
            _empleados = database.GetCollection<Empleado>("empleados");
        }

        public async Task<List<Empleado>> GetAllAsync() =>
            await _empleados.Find(_ => true).ToListAsync();

        public async Task<List<Empleado>> GetActivosAsync() =>
            await _empleados.Find(e => e.Activo).ToListAsync();

        public async Task<List<Empleado>> GetByJefaturaIdAsync(string jefaturaId) =>
            await _empleados.Find(e => e.JefaturaId == jefaturaId && e.Activo).ToListAsync();

        public async Task<Empleado?> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;
            return await _empleados.Find(e => e.Id == id).FirstOrDefaultAsync();
        }

        public async Task<Empleado?> GetByIdentificacionAsync(string identificacion) =>
            await _empleados.Find(e => e.Identificacion == identificacion).FirstOrDefaultAsync();

        public async Task CreateAsync(Empleado empleado) =>
            await _empleados.InsertOneAsync(empleado);

        public async Task<bool> UpdateAsync(string id, Empleado empleado)
        {
            if (!ObjectId.TryParse(id, out _)) return false;
            var result = await _empleados.ReplaceOneAsync(e => e.Id == id, empleado);
            return result.MatchedCount > 0;
        }

        public async Task<bool> InactivarAsync(string id, MongoDB.Driver.IClientSessionHandle? sesion = null)
        {
            if (!ObjectId.TryParse(id, out _)) return false;
            var update = Builders<Empleado>.Update.Set(e => e.Activo, false);
            var result = sesion == null
                ? await _empleados.UpdateOneAsync(e => e.Id == id, update)
                : await _empleados.UpdateOneAsync(sesion, e => e.Id == id && e.Activo, update);
            return result.MatchedCount > 0;
        }
    }
}