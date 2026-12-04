using MongoDB.Bson;
using MongoDB.Driver;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;

namespace NominaPro.API.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly IMongoCollection<Usuario> _usuarios;

        public UsuarioRepository(IMongoDatabase database)
        {
            _usuarios = database.GetCollection<Usuario>("usuarios");
        }

        public async Task<List<Usuario>> GetAllAsync() =>
            await _usuarios.Find(_ => true).ToListAsync();

        public async Task<Usuario?> GetByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;
            return await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();
        }

        public async Task<Usuario?> GetByCorreoAsync(string correo) =>
            await _usuarios.Find(u => u.Correo.ToLower() == correo.ToLower()).FirstOrDefaultAsync();

        public async Task<Usuario?> GetByEmpleadoIdAsync(string empleadoId)
        {
            if (!ObjectId.TryParse(empleadoId, out _)) return null;
            return await _usuarios.Find(u => u.EmpleadoId == empleadoId).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(Usuario usuario) =>
            await _usuarios.InsertOneAsync(usuario);

        public async Task UpdateAsync(string id, Usuario usuario) =>
            await _usuarios.ReplaceOneAsync(u => u.Id == id, usuario);

        public async Task<bool> SetActivoPorEmpleadoIdAsync(string empleadoId, bool activo, IClientSessionHandle? sesion = null)
        {
            if (!ObjectId.TryParse(empleadoId, out _)) return false;
            var update = Builders<Usuario>.Update.Set(u => u.Activo, activo);
            var result = sesion == null
                ? await _usuarios.UpdateManyAsync(u => u.EmpleadoId == empleadoId, update)
                : await _usuarios.UpdateManyAsync(sesion, u => u.EmpleadoId == empleadoId, update);
            return result.MatchedCount > 0;
        }

        public async Task<long> CountAsync() =>
            await _usuarios.CountDocumentsAsync(_ => true);
    }
}