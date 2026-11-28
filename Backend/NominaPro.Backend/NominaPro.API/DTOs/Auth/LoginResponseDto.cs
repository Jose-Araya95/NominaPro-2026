namespace NominaPro.API.DTOs.Auth
{
    public class LoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime Expiracion { get; set; }
        public UserProfileDto Usuario { get; set; } = new();
    }
}