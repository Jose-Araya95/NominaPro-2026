using MongoDB.Bson;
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
                    EmpleadoActivo = emp?.Activo ?? false,
                    Correo = u.Correo,
                    Rol = u.Rol,
                    Activo = u.Activo
                };
            }).ToList();
        }

        public async Task<(UsuarioResponseDto? Usuario, string? Error)> CreateAsync(CreateUsuarioDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.EmpleadoId) || !ObjectId.TryParse(dto.EmpleadoId, out _))
                return (null, "Debe seleccionar un empleado vinculado válido.");

            var emp = await _empleadoRepo.GetByIdAsync(dto.EmpleadoId);
            if (emp == null)
                return (null, "El empleado asociado no existe.");

            if (!emp.Activo)
                return (null, "No se puede crear un usuario para un empleado inactivo.");

            var usuarioPorEmpleado = await _usuarioRepo.GetByEmpleadoIdAsync(dto.EmpleadoId);
            if (usuarioPorEmpleado != null)
                return (null, "El empleado seleccionado ya tiene un usuario asignado.");

            var existente = await _usuarioRepo.GetByCorreoAsync(dto.Correo);
            if (existente != null)
                return (null, "Ya existe un usuario con ese correo electrónico.");

            var entity = new Usuario
            {
                EmpleadoId = dto.EmpleadoId,
                Correo = dto.Correo.Trim().ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Rol = dto.Rol,
                Activo = true
            };

            await _usuarioRepo.CreateAsync(entity);

            return (new UsuarioResponseDto
            {
                Id = entity.Id!,
                EmpleadoId = entity.EmpleadoId,
                EmpleadoNombre = emp.Nombre,
                EmpleadoActivo = emp.Activo,
                Correo = entity.Correo,
                Rol = entity.Rol,
                Activo = entity.Activo
            }, null);
        }

        public async Task<(bool Success, string? Error)> UpdateAsync(string id, UpdateUsuarioDto dto, string usuarioActualId)
        {
            var actual = await _usuarioRepo.GetByIdAsync(id);
            if (actual == null)
                return (false, "Usuario no encontrado.");

            if (string.IsNullOrWhiteSpace(dto.EmpleadoId) || !ObjectId.TryParse(dto.EmpleadoId, out _))
                return (false, "Debe seleccionar un empleado vinculado válido.");

            var emp = await _empleadoRepo.GetByIdAsync(dto.EmpleadoId);
            if (emp == null)
                return (false, "El empleado asociado no existe.");

            if (dto.Activo && !emp.Activo)
                return (false, "No se puede activar un usuario cuyo empleado está inactivo.");

            var usuarioPorEmpleado = await _usuarioRepo.GetByEmpleadoIdAsync(dto.EmpleadoId);
            if (usuarioPorEmpleado != null && usuarioPorEmpleado.Id != id)
                return (false, "El empleado seleccionado ya está vinculado a otro usuario.");

            var duplicado = await _usuarioRepo.GetByCorreoAsync(dto.Correo);
            if (duplicado != null && duplicado.Id != id)
                return (false, "Otro usuario ya utiliza ese correo electrónico.");

            if (id == usuarioActualId && !dto.Activo)
                return (false, "No puede desactivar su propia cuenta de usuario.");

            if (actual.Rol == "RRHHNomina" && actual.Activo && (!dto.Activo || dto.Rol != "RRHHNomina"))
            {
                var todos = await _usuarioRepo.GetAllAsync();
                var otrosAdminsActivos = todos.Count(u => u.Id != id && u.Rol == "RRHHNomina" && u.Activo);
                if (otrosAdminsActivos == 0)
                    return (false, "Debe existir al menos un usuario activo con rol RRHHNomina.");
            }

            actual.EmpleadoId = dto.EmpleadoId;
            actual.Correo = dto.Correo.Trim().ToLower();
            actual.Rol = dto.Rol;
            actual.Activo = dto.Activo;

            if (!string.IsNullOrWhiteSpace(dto.Password))
                actual.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            await _usuarioRepo.UpdateAsync(id, actual);
            return (true, null);
        }

        public async Task<(bool Success, string? Error)> CambiarEstadoAsync(string id, bool activo, string usuarioActualId)
        {
            var actual = await _usuarioRepo.GetByIdAsync(id);
            if (actual == null)
                return (false, "Usuario no encontrado.");

            if (id == usuarioActualId && !activo)
                return (false, "No puede desactivar su propia cuenta de usuario.");

            if (activo)
            {
                if (string.IsNullOrWhiteSpace(actual.EmpleadoId))
                    return (false, "No se puede activar un usuario sin empleado vinculado.");

                var emp = await _empleadoRepo.GetByIdAsync(actual.EmpleadoId);
                if (emp == null || !emp.Activo)
                    return (false, "No se puede activar el usuario porque el empleado vinculado está inactivo.");
            }
            else if (actual.Rol == "RRHHNomina" && actual.Activo)
            {
                var todos = await _usuarioRepo.GetAllAsync();
                var otrosAdminsActivos = todos.Count(u => u.Id != id && u.Rol == "RRHHNomina" && u.Activo);
                if (otrosAdminsActivos == 0)
                    return (false, "Debe existir al menos un usuario activo con rol RRHHNomina.");
            }

            actual.Activo = activo;
            await _usuarioRepo.UpdateAsync(id, actual);
            return (true, null);
        }
    }
}