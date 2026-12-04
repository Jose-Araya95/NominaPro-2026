using NominaPro.API.DTOs.Empleados;

namespace NominaPro.API.Services.Interfaces
{
    public interface IEmpleadoService
    {
        Task<List<EmpleadoResponseDto>> GetAllAsync();
        Task<List<EmpleadoResponseDto>> GetActivosAsync();
        Task<List<EmpleadoResponseDto>> GetByJefaturaAsync(string jefaturaId);
        Task<EmpleadoResponseDto?> GetByIdAsync(string id);
        Task<(EmpleadoResponseDto? Empleado, string? Error)> CreateAsync(CreateEmpleadoDto dto);
        Task<(bool Success, string? Error)> UpdateAsync(string id, UpdateEmpleadoDto dto);
        Task<bool> InactivarAsync(string id, MongoDB.Driver.IClientSessionHandle? sesion = null);
    }
}