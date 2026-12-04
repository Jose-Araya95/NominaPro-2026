using NominaPro.API.DTOs.Empleados;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Services
{
    public class EmpleadoService : IEmpleadoService
    {
        private readonly IEmpleadoRepository _empleadoRepo;
        private readonly IBaseRepository<Departamento> _deptoRepo;
        private readonly IUsuarioRepository _usuarioRepo;

        public EmpleadoService(
            IEmpleadoRepository empleadoRepo,
            IBaseRepository<Departamento> deptoRepo,
            IUsuarioRepository usuarioRepo)
        {
            _empleadoRepo = empleadoRepo;
            _deptoRepo = deptoRepo;
            _usuarioRepo = usuarioRepo;
        }

        public async Task<List<EmpleadoResponseDto>> GetAllAsync()
        {
            var empleados = await _empleadoRepo.GetAllAsync();
            return await MapListToDtoAsync(empleados);
        }

        public async Task<List<EmpleadoResponseDto>> GetActivosAsync()
        {
            var empleados = await _empleadoRepo.GetActivosAsync();
            return await MapListToDtoAsync(empleados);
        }

        public async Task<List<EmpleadoResponseDto>> GetByJefaturaAsync(string jefaturaId)
        {
            var empleados = await _empleadoRepo.GetByJefaturaIdAsync(jefaturaId);
            return await MapListToDtoAsync(empleados);
        }

        public async Task<EmpleadoResponseDto?> GetByIdAsync(string id)
        {
            var emp = await _empleadoRepo.GetByIdAsync(id);
            if (emp == null) return null;

            var deptos = await _deptoRepo.GetAllAsync();
            var todos = await _empleadoRepo.GetAllAsync();
            return MapToDto(emp, deptos, todos);
        }

        public async Task<(EmpleadoResponseDto? Empleado, string? Error)> CreateAsync(CreateEmpleadoDto dto)
        {
            var existente = await _empleadoRepo.GetByIdentificacionAsync(dto.Identificacion);
            if (existente != null)
                return (null, "Ya existe un empleado registrado con esa identificación.");

            var depto = await _deptoRepo.GetByIdAsync(dto.DepartamentoId);
            if (depto == null)
                return (null, "El departamento seleccionado no existe.");

            if (!string.IsNullOrWhiteSpace(dto.JefaturaId))
            {
                var jefe = await _empleadoRepo.GetByIdAsync(dto.JefaturaId);
                if (jefe == null)
                    return (null, "La jefatura directa seleccionada no existe.");
            }

            var entity = new Empleado
            {
                Identificacion = dto.Identificacion.Trim(),
                Nombre = dto.Nombre.Trim(),
                DepartamentoId = dto.DepartamentoId,
                Puesto = dto.Puesto.Trim(),
                JefaturaId = string.IsNullOrWhiteSpace(dto.JefaturaId) ? null : dto.JefaturaId,
                FechaIngreso = DateTime.SpecifyKind(dto.FechaIngreso.Date, DateTimeKind.Utc),
                SalarioBase = dto.SalarioBase,
                TipoJornada = dto.TipoJornada,
                Horario = dto.Horario,
                FotoBase64 = dto.FotoBase64,
                Activo = true
            };

            await _empleadoRepo.CreateAsync(entity);
            var createdDto = await GetByIdAsync(entity.Id!);
            return (createdDto, null);
        }

        public async Task<(bool Success, string? Error)> UpdateAsync(string id, UpdateEmpleadoDto dto)
        {
            var actual = await _empleadoRepo.GetByIdAsync(id);
            if (actual == null)
                return (false, "Empleado no encontrado.");

            var duplicado = await _empleadoRepo.GetByIdentificacionAsync(dto.Identificacion);
            if (duplicado != null && duplicado.Id != id)
                return (false, "Otra persona ya tiene registrada esa identificación.");

            var depto = await _deptoRepo.GetByIdAsync(dto.DepartamentoId);
            if (depto == null)
                return (false, "El departamento seleccionado no existe.");

            if (!string.IsNullOrWhiteSpace(dto.JefaturaId))
            {
                if (dto.JefaturaId == id)
                    return (false, "Un empleado no puede ser su propia jefatura.");

                var jefe = await _empleadoRepo.GetByIdAsync(dto.JefaturaId);
                if (jefe == null)
                    return (false, "La jefatura directa seleccionada no existe.");
            }

            actual.Identificacion = dto.Identificacion.Trim();
            actual.Nombre = dto.Nombre.Trim();
            actual.DepartamentoId = dto.DepartamentoId;
            actual.Puesto = dto.Puesto.Trim();
            actual.JefaturaId = string.IsNullOrWhiteSpace(dto.JefaturaId) ? null : dto.JefaturaId;
            actual.FechaIngreso = DateTime.SpecifyKind(dto.FechaIngreso.Date, DateTimeKind.Utc);
            actual.SalarioBase = dto.SalarioBase;
            actual.TipoJornada = dto.TipoJornada;
            actual.Horario = dto.Horario;
            actual.FotoBase64 = dto.FotoBase64;
            actual.Activo = dto.Activo;

            var updated = await _empleadoRepo.UpdateAsync(id, actual);
            if (updated && !dto.Activo)
                await _usuarioRepo.SetActivoPorEmpleadoIdAsync(id, false);

            return (updated, null);
        }

        public async Task<bool> InactivarAsync(string id, MongoDB.Driver.IClientSessionHandle? sesion = null)
        {
            var inactivado = await _empleadoRepo.InactivarAsync(id, sesion);
            if (inactivado)
                await _usuarioRepo.SetActivoPorEmpleadoIdAsync(id, false, sesion);

            return inactivado;
        }

        private async Task<List<EmpleadoResponseDto>> MapListToDtoAsync(List<Empleado> empleados)
        {
            var deptos = await _deptoRepo.GetAllAsync();
            var todos = await _empleadoRepo.GetAllAsync();
            return empleados.Select(e => MapToDto(e, deptos, todos)).ToList();
        }

        private static EmpleadoResponseDto MapToDto(Empleado emp, List<Departamento> deptos, List<Empleado> todos)
        {
            var depto = deptos.FirstOrDefault(d => d.Id == emp.DepartamentoId);
            var jefe = emp.JefaturaId != null ? todos.FirstOrDefault(j => j.Id == emp.JefaturaId) : null;

            return new EmpleadoResponseDto
            {
                Id = emp.Id!,
                Identificacion = emp.Identificacion,
                Nombre = emp.Nombre,
                DepartamentoId = emp.DepartamentoId,
                DepartamentoNombre = depto?.Nombre ?? "Sin departamento",
                Puesto = emp.Puesto,
                JefaturaId = emp.JefaturaId,
                JefaturaNombre = jefe?.Nombre,
                FechaIngreso = emp.FechaIngreso,
                SalarioBase = emp.SalarioBase,
                TipoJornada = emp.TipoJornada,
                Horario = emp.Horario,
                FotoBase64 = emp.FotoBase64,
                Activo = emp.Activo
            };
        }
    }
}