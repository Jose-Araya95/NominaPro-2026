using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using NominaPro.API.DTOs.Auth;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;
using NominaPro.API.Settings;

namespace NominaPro.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IMongoCollection<Empleado> _empleados;
        private readonly JwtSettings _jwtSettings;

        public AuthService(
            IUsuarioRepository usuarioRepository,
            IMongoDatabase database,
            IOptions<JwtSettings> jwtSettings)
        {
            _usuarioRepository = usuarioRepository;
            _empleados = database.GetCollection<Empleado>("empleados");
            _jwtSettings = jwtSettings.Value;
        }

        public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
        {
            var usuario = await _usuarioRepository.GetByCorreoAsync(request.Correo);
            if (usuario == null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.PasswordHash))
                return null;

            Empleado? empleado = null;
            if (!string.IsNullOrEmpty(usuario.EmpleadoId))
            {
                empleado = await _empleados.Find(e => e.Id == usuario.EmpleadoId).FirstOrDefaultAsync();
                if (empleado != null && !empleado.Activo)
                    return null; // No permitir login si el empleado fue inactivado
            }

            var nombreMostrar = empleado?.Nombre ?? "Administrador Sistema";
            var expiracion = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id!),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Correo),
                new Claim(ClaimTypes.NameIdentifier, usuario.Id!),
                new Claim(ClaimTypes.Role, usuario.Rol),
                new Claim("empleadoId", usuario.EmpleadoId ?? string.Empty),
                new Claim("nombre", nombreMostrar)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: expiracion,
                signingCredentials: creds
            );

            return new LoginResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                Expiracion = expiracion,
                Usuario = new UserProfileDto
                {
                    Id = usuario.Id!,
                    EmpleadoId = usuario.EmpleadoId,
                    Nombre = nombreMostrar,
                    Correo = usuario.Correo,
                    Rol = usuario.Rol
                }
            };
        }

        public async Task<UserProfileDto?> GetCurrentUserAsync(string usuarioId)
        {
            var usuario = await _usuarioRepository.GetByIdAsync(usuarioId);
            if (usuario == null) return null;

            string nombreMostrar = "Administrador Sistema";
            if (!string.IsNullOrEmpty(usuario.EmpleadoId))
            {
                var empleado = await _empleados.Find(e => e.Id == usuario.EmpleadoId).FirstOrDefaultAsync();
                if (empleado != null) nombreMostrar = empleado.Nombre;
            }

            return new UserProfileDto
            {
                Id = usuario.Id!,
                EmpleadoId = usuario.EmpleadoId,
                Nombre = nombreMostrar,
                Correo = usuario.Correo,
                Rol = usuario.Rol
            };
        }
    }
}