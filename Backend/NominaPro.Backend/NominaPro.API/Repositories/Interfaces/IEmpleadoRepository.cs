using NominaPro.API.Entities;

namespace NominaPro.API.Repositories.Interfaces
{
    public interface IEmpleadoRepository
    {
        Task<List<Empleado>> GetAllAsync();
        Task<List<Empleado>> GetActivosAsync();
        Task<List<Empleado>> GetByJefaturaIdAsync(string jefaturaId);
        Task<Empleado?> GetByIdAsync(string id);
        Task<Empleado?> GetByIdentificacionAsync(string identificacion);
        Task CreateAsync(Empleado empleado);
        Task<bool> UpdateAsync(string id, Empleado empleado);
        Task<bool> InactivarAsync(string id, MongoDB.Driver.IClientSessionHandle? sesion = null);
    }
}