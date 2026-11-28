using NominaPro.API.DTOs.Usuarios;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Services
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IUsuarioRepository _usuarioRepo;
        private readonly IEmpleadoRepository _empleadoRepo;

        public UsuarioService(IUsuarioRepository usuarioRepo, IEmpleadoRepository empleadoRepo)
        {
            _usuarioRepo = usuarioRepo;
            _empleadoRepo = empleadoRepo;
        }

        public async Task<List<UsuarioResponseDto>> GetAllAsync()
        {
            var usuarios = await _usuarioRepo.GetAllAsync();
            var empleados = await _empleadoRepo.GetAllAsync();

            return usuarios.Select(u =>
            {
                var emp = u.EmpleadoId != null ? empleados.FirstOrDefault(e => e.Id == u.EmpleadoId) : null;
                return new UsuarioResponseDto
                {
                    Id = u.Id!,
                    EmpleadoId = u.EmpleadoId,
                    EmpleadoNombre = emp?.Nombre ?? "Sin empleado vinculado",
                    Correo = u.Correo,
                    Rol = u.Rol
                };
            }).ToList();
        }

        public async Task<(UsuarioResponseDto? Usuario, string? Error)> CreateAsync(CreateUsuarioDto dto)
        {
            var existente = await _usuarioRepo.GetByCorreoAsync(dto.Correo);
            if (existente != null)
                return (null, "Ya existe un usuario con ese correo electrónico.");

            string empleadoNombre = "Sin empleado vinculado";
            if (!string.IsNullOrWhiteSpace(dto.EmpleadoId))
            {
                var emp = await _empleadoRepo.GetByIdAsync(dto.EmpleadoId);
                if (emp == null)
                    return (null, "El empleado asociado no existe.");
                empleadoNombre = emp.Nombre;
            }

            var entity = new Usuario
            {
                EmpleadoId = string.IsNullOrWhiteSpace(dto.EmpleadoId) ? null : dto.EmpleadoId,
                Correo = dto.Correo.Trim().ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Rol = dto.Rol
            };

            await _usuarioRepo.CreateAsync(entity);

            return (new UsuarioResponseDto
            {
                Id = entity.Id!,
                EmpleadoId = entity.EmpleadoId,
                EmpleadoNombre = empleadoNombre,
                Correo = entity.Correo,
                Rol = entity.Rol
            }, null);
        }

        public async Task<(bool Success, string? Error)> UpdateAsync(string id, UpdateUsuarioDto dto)
        {
            var actual = await _usuarioRepo.GetByIdAsync(id);
            if (actual == null)
                return (false, "Usuario no encontrado.");

            var duplicado = await _usuarioRepo.GetByCorreoAsync(dto.Correo);
            if (duplicado != null && duplicado.Id != id)
                return (false, "Otro usuario ya utiliza ese correo electrónico.");

            if (!string.IsNullOrWhiteSpace(dto.EmpleadoId))
            {
                var emp = await _empleadoRepo.GetByIdAsync(dto.EmpleadoId);
                if (emp == null)
                    return (false, "El empleado asociado no existe.");
            }

            actual.EmpleadoId = string.IsNullOrWhiteSpace(dto.EmpleadoId) ? null : dto.EmpleadoId;
            actual.Correo = dto.Correo.Trim().ToLower();
            actual.Rol = dto.Rol;

            if (!string.IsNullOrWhiteSpace(dto.Password))
                actual.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            await _usuarioRepo.UpdateAsync(id, actual);
            return (true, null);
        }
    }
}