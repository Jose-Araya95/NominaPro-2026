using MongoDB.Driver;
using NominaPro.API.Entities;

namespace NominaPro.API.Repositories.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<List<Usuario>> GetAllAsync();
        Task<Usuario?> GetByIdAsync(string id);
        Task<Usuario?> GetByCorreoAsync(string correo);
        Task<Usuario?> GetByEmpleadoIdAsync(string empleadoId);
        Task CreateAsync(Usuario usuario);
        Task UpdateAsync(string id, Usuario usuario);
        Task<bool> SetActivoPorEmpleadoIdAsync(string empleadoId, bool activo, IClientSessionHandle? sesion = null);
        Task<long> CountAsync();
    }
}