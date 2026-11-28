using NominaPro.API.DTOs.Auth;

namespace NominaPro.API.Services.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponseDto?> LoginAsync(LoginRequestDto request);
        Task<UserProfileDto?> GetCurrentUserAsync(string usuarioId);
    }
}