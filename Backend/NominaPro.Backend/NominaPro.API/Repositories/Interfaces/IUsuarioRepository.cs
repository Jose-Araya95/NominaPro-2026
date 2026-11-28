using NominaPro.API.Entities;

namespace NominaPro.API.Repositories.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<List<Usuario>> GetAllAsync();
        Task<Usuario?> GetByIdAsync(string id);
        Task<Usuario?> GetByCorreoAsync(string correo);
        Task CreateAsync(Usuario usuario);
        Task UpdateAsync(string id, Usuario usuario);
        Task<long> CountAsync();
    }
}