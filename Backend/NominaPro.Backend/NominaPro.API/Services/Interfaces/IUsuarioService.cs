using NominaPro.API.DTOs.Usuarios;

namespace NominaPro.API.Services.Interfaces
{
    public interface IUsuarioService
    {
        Task<List<UsuarioResponseDto>> GetAllAsync();
        Task<(UsuarioResponseDto? Usuario, string? Error)> CreateAsync(CreateUsuarioDto dto);
        Task<(bool Success, string? Error)> UpdateAsync(string id, UpdateUsuarioDto dto, string usuarioActualId);
        Task<(bool Success, string? Error)> CambiarEstadoAsync(string id, bool activo, string usuarioActualId);
    }
}