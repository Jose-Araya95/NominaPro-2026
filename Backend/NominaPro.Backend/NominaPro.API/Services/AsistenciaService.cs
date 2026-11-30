using MongoDB.Bson;
using NominaPro.API.DTOs.Asistencia;
using NominaPro.API.DTOs.Empleados;
using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.DTOs.Usuarios;
using NominaPro.API.Entities;
using NominaPro.API.Helpers;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Services
{
    public class AsistenciaService : IAsistenciaService
    {
        private const int ToleranciaMinutos = 0;
        private const string RolRrhh = "RRHHNomina";
        private const string RolJefatura = "Jefatura";

        private static readonly TimeOnly HoraEntradaDefecto = new(8, 0);
        private static readonly TimeOnly HoraSalidaDefecto = new(17, 0);
        private static readonly string[] DiasLaboralesDefecto =
            { "lunes", "martes", "miercoles", "jueves", "viernes" };

        private readonly IMarcaAsistenciaRepository _marcaRepo;
        private readonly IEmpleadoService _empleadoService;
        private readonly ICatalogoService _catalogoService;
        private readonly IUsuarioService _usuarioService;
        private readonly ISolicitudConsultaService _solicitudConsultaService;

        public AsistenciaService(
            IMarcaAsistenciaRepository marcaRepo,
            IEmpleadoService empleadoService,
            ICatalogoService catalogoService,
            IUsuarioService usuarioService,
            ISolicitudConsultaService solicitudConsultaService)
        {
            _marcaRepo = marcaRepo;
            _empleadoService = empleadoService;
            _catalogoService = catalogoService;
            _usuarioService = usuarioService;
            _solicitudConsultaService = solicitudConsultaService;
        }

        // ------------------------------------------------------------------
        // Marcaciones
        // ------------------------------------------------------------------

        public async Task<ResultadoAsistencia<MarcaAsistenciaDto>> RegistrarEntradaAsync(UsuarioContexto contexto)
        {
            var (empleado, error) = await ObtenerEmpleadoPropioAsync(contexto);
            if (empleado == null) return ResultadoAsistencia<MarcaAsistenciaDto>.Falla(error!);
            if (!empleado.Activo)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Falla(
                    "El empleado se encuentra inactivo y no puede registrar marcaciones.");

            var ultima = await _marcaRepo.GetUltimaMarcaAsync(empleado.Id);
            if (ultima != null && ultima.TipoMarca == TiposMarca.Entrada)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Falla(
                    "Ya existe una entrada registrada sin salida. Registre primero la salida.");

            var marca = new MarcaAsistencia
            {
                EmpleadoId = empleado.Id,
                TipoMarca = TiposMarca.Entrada,
                FechaHora = HoraCostaRica.AhoraUtc()
            };

            await _marcaRepo.CreateAsync(marca);

            var feriados = await ObtenerFeriadosAsync();
            return ResultadoAsistencia<MarcaAsistenciaDto>.Ok(MapMarca(marca, empleado, feriados));
        }

        public async Task<ResultadoAsistencia<MarcaAsistenciaDto>> RegistrarSalidaAsync(UsuarioContexto contexto)
        {
            var (empleado, error) = await ObtenerEmpleadoPropioAsync(contexto);
            if (empleado == null) return ResultadoAsistencia<MarcaAsistenciaDto>.Falla(error!);
            if (!empleado.Activo)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Falla(
                    "El empleado se encuentra inactivo y no puede registrar marcaciones.");

            var ultima = await _marcaRepo.GetUltimaMarcaAsync(empleado.Id);
            if (ultima == null || ultima.TipoMarca != TiposMarca.Entrada)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Falla(
                    "No existe una entrada pendiente. Registre primero la entrada.");

            var marca = new MarcaAsistencia
            {
                EmpleadoId = empleado.Id,
                TipoMarca = TiposMarca.Salida,
                FechaHora = HoraCostaRica.AhoraUtc()
            };

            await _marcaRepo.CreateAsync(marca);

            var feriados = await ObtenerFeriadosAsync();
            return ResultadoAsistencia<MarcaAsistenciaDto>.Ok(MapMarca(marca, empleado, feriados));
        }

        public async Task<ResultadoAsistencia<List<MarcaAsistenciaDto>>> GetMisMarcasAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro)
        {
            var (empleado, error) = await ObtenerEmpleadoPropioAsync(contexto);
            if (empleado == null)
                return ResultadoAsistencia<List<MarcaAsistenciaDto>>.Falla(error!);

            var hoy = HoraCostaRica.HoyLocal();
            var (rango, errorRango) = ResolverPeriodo(
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.Mes,
                filtro.Anio,
                hoy.AddDays(-30),
                hoy);

            if (rango == null)
                return ResultadoAsistencia<List<MarcaAsistenciaDto>>.Falla(errorRango!);

            if (!string.IsNullOrWhiteSpace(filtro.TipoMarca) && !TipoMarcaValido(filtro.TipoMarca))
                return ResultadoAsistencia<List<MarcaAsistenciaDto>>.Falla(
                    "El tipo de marca debe ser 'Entrada' o 'Salida'.");

            var marcas = await _marcaRepo.GetByEmpleadoAsync(
                empleado.Id,
                rango.DesdeUtc,
                rango.HastaUtcExclusivo);

            var feriados = await ObtenerFeriadosAsync();
            var resultado = marcas
                .Where(m => string.IsNullOrWhiteSpace(filtro.TipoMarca)
                            || m.TipoMarca.Equals(filtro.TipoMarca, StringComparison.OrdinalIgnoreCase))
                .Select(m => MapMarca(m, empleado, feriados))
                .OrderByDescending(m => m.FechaHora)
                .ToList();

            return ResultadoAsistencia<List<MarcaAsistenciaDto>>.Ok(resultado);
        }

        public async Task<ResultadoAsistencia<MarcaAsistenciaDto>> GetMarcaPorIdAsync(
            UsuarioContexto contexto,
            string id)
        {
            var marca = await _marcaRepo.GetByIdAsync(id);
            if (marca == null)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Ausente("Marcación no encontrada.");

            var permiso = await PuedeVerEmpleadoAsync(contexto, marca.EmpleadoId);
            if (!permiso.Exito)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Prohibicion(permiso.Error!);

            var empleado = await _empleadoService.GetByIdAsync(marca.EmpleadoId);
            if (empleado == null)
                return ResultadoAsistencia<MarcaAsistenciaDto>.Ausente("Empleado no encontrado.");

            var feriados = await ObtenerFeriadosAsync();
            return ResultadoAsistencia<MarcaAsistenciaDto>.Ok(MapMarca(marca, empleado, feriados));
        }

        // ------------------------------------------------------------------
        // Consultas de asistencia
        // ------------------------------------------------------------------

        public async Task<ResultadoAsistencia<List<RegistroAsistenciaDto>>> GetAsistenciaGeneralAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro)
        {
            var empleadosResultado = await ObtenerEmpleadosFiltradosAsync(contexto, filtro);
            if (!empleadosResultado.Exito)
                return new ResultadoAsistencia<List<RegistroAsistenciaDto>>
                {
                    Error = empleadosResultado.Error,
                    Prohibido = empleadosResultado.Prohibido,
                    NoEncontrado = empleadosResultado.NoEncontrado
                };

            var empleados = empleadosResultado.Data!;
            if (empleados.Count == 0)
                return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Ok(new List<RegistroAsistenciaDto>());

            var hoy = HoraCostaRica.HoyLocal();
            var (rango, errorRango) = ResolverPeriodo(
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.Mes,
                filtro.Anio,
                new DateOnly(hoy.Year, hoy.Month, 1),
                hoy);

            if (rango == null)
                return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Falla(errorRango!);

            var ids = empleados.Select(e => e.Id).ToList();
            var marcas = await _marcaRepo.GetByEmpleadosAsync(
                ids,
                rango.DesdeUtc.AddDays(-1),
                rango.HastaUtcExclusivo.AddDays(1));

            var feriados = await ObtenerFeriadosAsync();
            var marcasPorEmpleado = marcas
                .GroupBy(m => m.EmpleadoId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var filas = new List<RegistroAsistenciaDto>();
            foreach (var empleado in empleados)
            {
                if (!marcasPorEmpleado.TryGetValue(empleado.Id, out var marcasEmpleado)) continue;

                filas.AddRange(ConstruirRegistrosDiarios(
                    empleado,
                    marcasEmpleado,
                    rango,
                    feriados,
                    incluirDiasSinMarcas: false));
            }

            return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Ok(
                filas
                    .OrderByDescending(f => f.Fecha)
                    .ThenByDescending(f => f.HoraEntrada ?? f.HoraSalida)
                    .ThenBy(f => f.EmpleadoNombre)
                    .ToList());
        }

        public async Task<ResultadoAsistencia<List<RegistroAsistenciaDto>>> GetAsistenciaEmpleadoAsync(
            UsuarioContexto contexto,
            string empleadoId,
            AsistenciaFiltroDto filtro)
        {
            if (!ObjectId.TryParse(empleadoId, out _))
                return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Falla("Identificador de empleado inválido.");

            var permiso = await PuedeVerEmpleadoAsync(contexto, empleadoId);
            if (!permiso.Exito)
                return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Prohibicion(permiso.Error!);

            var empleado = await _empleadoService.GetByIdAsync(empleadoId);
            if (empleado == null)
                return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Ausente("Empleado no encontrado.");

            var hoy = HoraCostaRica.HoyLocal();
            var (rango, errorRango) = ResolverPeriodo(
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.Mes,
                filtro.Anio,
                hoy.AddDays(-30),
                hoy);

            if (rango == null)
                return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Falla(errorRango!);

            var marcas = await _marcaRepo.GetByEmpleadoAsync(
                empleadoId,
                rango.DesdeUtc.AddDays(-1),
                rango.HastaUtcExclusivo.AddDays(1));

            var feriados = await ObtenerFeriadosAsync();
            var filas = ConstruirRegistrosDiarios(
                empleado,
                marcas,
                rango,
                feriados,
                incluirDiasSinMarcas: true);

            // Clasificación diaria para la vista del colaborador: una ausencia
            // cubierta por un permiso o vacaciones aprobadas se muestra como
            // "Justificado". El resumen mensual conserva su propia clasificación.
            var justificaciones =
                await _solicitudConsultaService.ObtenerPermisosYVacacionesAprobadasAsync(
                    new[] { empleadoId },
                    rango.Desde,
                    rango.Hasta);

            foreach (var fila in filas)
            {
                if (fila.Estado != "Ausente")
                    continue;

                var justificacion = justificaciones.FirstOrDefault(j =>
                    j.FechaInicio <= fila.Fecha && fila.Fecha <= j.FechaFin);

                if (justificacion == null)
                    continue;

                fila.Estado = "Justificado";
                fila.Observaciones.Add(
                    justificacion.Origen == "Vacacion"
                        ? "Vacaciones aprobadas."
                        : "Permiso aprobado.");
            }

            return ResultadoAsistencia<List<RegistroAsistenciaDto>>.Ok(
                filas
                    .OrderByDescending(f => f.Fecha)
                    .ThenByDescending(f => f.HoraEntrada ?? f.HoraSalida)
                    .ToList());
        }

        public async Task<ResultadoAsistencia<ResumenMensualDto>> GetResumenMensualAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro)
        {
            var empleadosResultado = await ObtenerEmpleadosFiltradosAsync(contexto, filtro);
            if (!empleadosResultado.Exito)
                return new ResultadoAsistencia<ResumenMensualDto>
                {
                    Error = empleadosResultado.Error,
                    Prohibido = empleadosResultado.Prohibido,
                    NoEncontrado = empleadosResultado.NoEncontrado
                };

            var empleados = empleadosResultado.Data!;
            var hoy = HoraCostaRica.HoyLocal();
            var (rango, errorRango) = ResolverPeriodo(
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.Mes,
                filtro.Anio,
                new DateOnly(hoy.Year, hoy.Month, 1),
                hoy);

            if (rango == null)
                return ResultadoAsistencia<ResumenMensualDto>.Falla(errorRango!);

            var ids = empleados.Select(e => e.Id).ToList();
            var marcas = ids.Count == 0
                ? new List<MarcaAsistencia>()
                : await _marcaRepo.GetByEmpleadosAsync(
                    ids,
                    rango.DesdeUtc.AddDays(-1),
                    rango.HastaUtcExclusivo.AddDays(1));

            var feriados = await ObtenerFeriadosAsync();
            var justificaciones = ids.Count == 0
                ? new List<DiaJustificadoDto>()
                : await _solicitudConsultaService.ObtenerPermisosYVacacionesAprobadasAsync(
                    ids,
                    rango.Desde,
                    rango.Hasta);
            var justificacionesPorEmpleado = justificaciones
                .GroupBy(j => j.EmpleadoId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var marcasPorEmpleado = marcas
                .GroupBy(m => m.EmpleadoId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var resumenes = new List<ResumenEmpleadoDto>();
            foreach (var empleado in empleados)
            {
                var marcasEmpleado = marcasPorEmpleado.TryGetValue(empleado.Id, out var lista)
                    ? lista
                    : new List<MarcaAsistencia>();
                var justificacionesEmpleado = justificacionesPorEmpleado.TryGetValue(empleado.Id, out var listaJust)
                    ? listaJust
                    : new List<DiaJustificadoDto>();

                resumenes.Add(CalcularResumen(empleado, marcasEmpleado, rango, feriados, justificacionesEmpleado));
            }

            resumenes = resumenes
                .OrderBy(r => r.DepartamentoNombre)
                .ThenBy(r => r.EmpleadoNombre)
                .ToList();

            return ResultadoAsistencia<ResumenMensualDto>.Ok(new ResumenMensualDto
            {
                Mes = rango.Desde.Month,
                Anio = rango.Desde.Year,
                Desde = rango.Desde,
                Hasta = rango.Hasta,
                Resumenes = resumenes,
                Totales = CalcularTotales(resumenes)
            });
        }

        // ------------------------------------------------------------------
        // Ajustes manuales
        // ------------------------------------------------------------------

        public async Task<ResultadoAsistencia<bool>> AjustarMarcaAsync(
            UsuarioContexto contexto,
            string marcaId,
            AjustarMarcaDto dto)
        {
            if (!EsRrhh(contexto))
                return ResultadoAsistencia<bool>.Prohibicion(
                    "Solo Recursos Humanos y Nómina puede ajustar marcaciones.");

            if (!ObjectId.TryParse(contexto.UsuarioId, out _))
                return ResultadoAsistencia<bool>.Falla("No fue posible identificar al usuario que realiza el ajuste.");

            if (string.IsNullOrWhiteSpace(dto.Justificacion) || dto.Justificacion.Trim().Length < 5)
                return ResultadoAsistencia<bool>.Falla(
                    "La justificación es obligatoria y debe tener al menos 5 caracteres.");

            var marca = await _marcaRepo.GetByIdAsync(marcaId);
            if (marca == null)
                return ResultadoAsistencia<bool>.Ausente("Marcación no encontrada.");

            var nuevaFecha = HoraCostaRica.ToUtc(dto.FechaHoraNueva);
            if (nuevaFecha > HoraCostaRica.AhoraUtc().AddMinutes(1))
                return ResultadoAsistencia<bool>.Falla("No se puede ajustar una marcación a una fecha futura.");

            if (Math.Abs((nuevaFecha - marca.FechaHora).TotalSeconds) < 1)
                return ResultadoAsistencia<bool>.Falla("La nueva fecha y hora es igual a la actual.");

            var marcasEmpleado = await _marcaRepo.GetByEmpleadoAsync(marca.EmpleadoId, null, null);
            var ordenadas = marcasEmpleado
                .Select(m => new
                {
                    Marca = m,
                    Fecha = m.Id == marca.Id ? nuevaFecha : m.FechaHora
                })
                .OrderBy(x => x.Fecha)
                .ToList();

            if (ordenadas.GroupBy(x => x.Fecha).Any(g => g.Count() > 1))
                return ResultadoAsistencia<bool>.Falla(
                    "La nueva fecha y hora coincide con otra marcación del mismo empleado.");

            var esperado = TiposMarca.Entrada;
            foreach (var item in ordenadas)
            {
                if (!item.Marca.TipoMarca.Equals(esperado, StringComparison.OrdinalIgnoreCase))
                    return ResultadoAsistencia<bool>.Falla(
                        "El ajuste genera una secuencia inválida de marcaciones. " +
                        "La secuencia debe alternar Entrada y Salida comenzando por Entrada.");

                esperado = esperado == TiposMarca.Entrada ? TiposMarca.Salida : TiposMarca.Entrada;
            }

            var actualizado = await _marcaRepo.UpdateFechaHoraAsync(marca.Id!, nuevaFecha);
            if (!actualizado)
                return ResultadoAsistencia<bool>.Falla("No fue posible actualizar la marcación.");

            await _marcaRepo.CreateAjusteAsync(new AjusteAsistencia
            {
                MarcaId = marca.Id!,
                EmpleadoId = marca.EmpleadoId,
                FechaHoraAnterior = marca.FechaHora,
                FechaHoraNueva = nuevaFecha,
                Justificacion = dto.Justificacion.Trim(),
                ModificadoPor = contexto.UsuarioId,
                FechaModificacion = HoraCostaRica.AhoraUtc()
            });

            return ResultadoAsistencia<bool>.Ok(true);
        }

        public async Task<ResultadoAsistencia<List<AjusteAsistenciaDto>>> GetAjustesAsync(
            UsuarioContexto contexto,
            AjusteFiltroDto filtro)
        {
            if (!EsRrhh(contexto))
                return ResultadoAsistencia<List<AjusteAsistenciaDto>>.Prohibicion(
                    "Solo Recursos Humanos y Nómina puede consultar el historial de ajustes.");

            if (!string.IsNullOrWhiteSpace(filtro.EmpleadoId) && !ObjectId.TryParse(filtro.EmpleadoId, out _))
                return ResultadoAsistencia<List<AjusteAsistenciaDto>>.Falla("Identificador de empleado inválido.");

            if (!string.IsNullOrWhiteSpace(filtro.MarcaId) && !ObjectId.TryParse(filtro.MarcaId, out _))
                return ResultadoAsistencia<List<AjusteAsistenciaDto>>.Falla("Identificador de marcación inválido.");

            var hoy = HoraCostaRica.HoyLocal();
            var (rango, errorRango) = ResolverPeriodo(
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.Mes,
                filtro.Anio,
                new DateOnly(hoy.Year, hoy.Month, 1),
                hoy);

            if (rango == null)
                return ResultadoAsistencia<List<AjusteAsistenciaDto>>.Falla(errorRango!);

            var ajustes = await _marcaRepo.GetAjustesAsync(
                filtro.EmpleadoId,
                filtro.MarcaId,
                rango.DesdeUtc,
                rango.HastaUtcExclusivo);

            if (ajustes.Count == 0)
                return ResultadoAsistencia<List<AjusteAsistenciaDto>>.Ok(new List<AjusteAsistenciaDto>());

            var empleados = await _empleadoService.GetAllAsync();
            var empleadosPorId = empleados.ToDictionary(e => e.Id);

            var usuarios = await _usuarioService.GetAllAsync();
            var usuariosPorId = usuarios.ToDictionary(u => u.Id);

            var marcas = await _marcaRepo.GetByIdsAsync(ajustes.Select(a => a.MarcaId));
            var marcasPorId = marcas.Where(m => m.Id != null).ToDictionary(m => m.Id!);

            var resultado = ajustes.Select(a =>
            {
                empleadosPorId.TryGetValue(a.EmpleadoId, out var empleado);
                usuariosPorId.TryGetValue(a.ModificadoPor, out var usuario);
                marcasPorId.TryGetValue(a.MarcaId, out var marca);

                return new AjusteAsistenciaDto
                {
                    Id = a.Id ?? string.Empty,
                    MarcaId = a.MarcaId,
                    EmpleadoId = a.EmpleadoId,
                    EmpleadoNombre = empleado?.Nombre ?? "Empleado no encontrado",
                    TipoMarca = marca?.TipoMarca ?? string.Empty,
                    FechaHoraAnterior = DateTime.SpecifyKind(a.FechaHoraAnterior, DateTimeKind.Utc),
                    FechaHoraNueva = DateTime.SpecifyKind(a.FechaHoraNueva, DateTimeKind.Utc),
                    Justificacion = a.Justificacion,
                    ModificadoPor = a.ModificadoPor,
                    ModificadoPorNombre = usuario?.EmpleadoNombre ?? "Usuario no encontrado",
                    ModificadoPorCorreo = usuario?.Correo ?? string.Empty,
                    FechaModificacion = DateTime.SpecifyKind(a.FechaModificacion, DateTimeKind.Utc)
                };
            }).ToList();

            return ResultadoAsistencia<List<AjusteAsistenciaDto>>.Ok(resultado);
        }

        // ------------------------------------------------------------------
        // Alcance y autorización
        // ------------------------------------------------------------------

        private async Task<(EmpleadoResponseDto? Empleado, string? Error)> ObtenerEmpleadoPropioAsync(
            UsuarioContexto contexto)
        {
            if (string.IsNullOrWhiteSpace(contexto.EmpleadoId))
                return (null, "El usuario autenticado no está vinculado a un empleado.");

            var empleado = await _empleadoService.GetByIdAsync(contexto.EmpleadoId);
            return empleado == null
                ? (null, "Empleado no encontrado.")
                : (empleado, null);
        }

        private async Task<ResultadoAsistencia<List<EmpleadoResponseDto>>> ObtenerEmpleadosEnAlcanceAsync(
            UsuarioContexto contexto)
        {
            if (EsRrhh(contexto))
                return ResultadoAsistencia<List<EmpleadoResponseDto>>.Ok(await _empleadoService.GetAllAsync());

            if (string.IsNullOrWhiteSpace(contexto.EmpleadoId))
                return ResultadoAsistencia<List<EmpleadoResponseDto>>.Falla(
                    "El usuario autenticado no está vinculado a un empleado.");

            var propio = await _empleadoService.GetByIdAsync(contexto.EmpleadoId);
            if (propio == null)
                return ResultadoAsistencia<List<EmpleadoResponseDto>>.Falla("Empleado no encontrado.");

            if (contexto.Rol.Equals(RolJefatura, StringComparison.OrdinalIgnoreCase))
            {
                var subordinados = await _empleadoService.GetByJefaturaAsync(contexto.EmpleadoId);
                if (subordinados.All(e => e.Id != propio.Id))
                    subordinados.Add(propio);

                return ResultadoAsistencia<List<EmpleadoResponseDto>>.Ok(subordinados);
            }

            return ResultadoAsistencia<List<EmpleadoResponseDto>>.Ok(
                new List<EmpleadoResponseDto> { propio });
        }

        private async Task<ResultadoAsistencia<List<EmpleadoResponseDto>>> ObtenerEmpleadosFiltradosAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro)
        {
            var alcance = await ObtenerEmpleadosEnAlcanceAsync(contexto);
            if (!alcance.Exito) return alcance;

            var empleados = alcance.Data!;

            if (!string.IsNullOrWhiteSpace(filtro.DepartamentoId))
            {
                if (!ObjectId.TryParse(filtro.DepartamentoId, out _))
                    return ResultadoAsistencia<List<EmpleadoResponseDto>>.Falla(
                        "Identificador de departamento inválido.");

                empleados = empleados
                    .Where(e => e.DepartamentoId == filtro.DepartamentoId)
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(filtro.EmpleadoId))
            {
                if (!ObjectId.TryParse(filtro.EmpleadoId, out _))
                    return ResultadoAsistencia<List<EmpleadoResponseDto>>.Falla(
                        "Identificador de empleado inválido.");

                var solicitado = empleados.FirstOrDefault(e => e.Id == filtro.EmpleadoId);
                if (solicitado == null)
                {
                    var existe = await _empleadoService.GetByIdAsync(filtro.EmpleadoId);
                    return existe == null
                        ? ResultadoAsistencia<List<EmpleadoResponseDto>>.Ausente("Empleado no encontrado.")
                        : ResultadoAsistencia<List<EmpleadoResponseDto>>.Prohibicion(
                            "No tiene permiso para consultar la asistencia de ese empleado.");
                }

                empleados = new List<EmpleadoResponseDto> { solicitado };
            }

            return ResultadoAsistencia<List<EmpleadoResponseDto>>.Ok(empleados);
        }

        private async Task<ResultadoAsistencia<bool>> PuedeVerEmpleadoAsync(
            UsuarioContexto contexto,
            string empleadoId)
        {
            if (EsRrhh(contexto)) return ResultadoAsistencia<bool>.Ok(true);

            if (string.IsNullOrWhiteSpace(contexto.EmpleadoId))
                return ResultadoAsistencia<bool>.Prohibicion(
                    "El usuario autenticado no está vinculado a un empleado.");

            if (contexto.EmpleadoId == empleadoId)
                return ResultadoAsistencia<bool>.Ok(true);

            if (contexto.Rol.Equals(RolJefatura, StringComparison.OrdinalIgnoreCase))
            {
                var subordinados = await _empleadoService.GetByJefaturaAsync(contexto.EmpleadoId);
                if (subordinados.Any(e => e.Id == empleadoId))
                    return ResultadoAsistencia<bool>.Ok(true);
            }

            return ResultadoAsistencia<bool>.Prohibicion(
                "No tiene permiso para consultar la asistencia de ese empleado.");
        }

        private static bool EsRrhh(UsuarioContexto contexto) =>
            contexto.Rol.Equals(RolRrhh, StringComparison.OrdinalIgnoreCase);

        // ------------------------------------------------------------------
        // Cálculos de asistencia
        // ------------------------------------------------------------------

        private List<RegistroAsistenciaDto> ConstruirRegistrosDiarios(
            EmpleadoResponseDto empleado,
            List<MarcaAsistencia> marcas,
            RangoPeriodo rango,
            HashSet<DateOnly> feriados,
            bool incluirDiasSinMarcas)
        {
            var calculo = CrearContextoCalculo(empleado, feriados);
            var filas = new List<RegistroAsistenciaDto>();
            var hoy = HoraCostaRica.HoyLocal();
            var ahora = HoraCostaRica.AhoraLocal();

            var pares = EmparejarMarcas(marcas);
            var paresPorFecha = new Dictionary<DateOnly, List<(MarcaAsistencia? Entrada, MarcaAsistencia? Salida)>>();

            foreach (var par in pares)
            {
                var referencia = par.Entrada ?? par.Salida;
                if (referencia == null) continue;

                var fecha = HoraCostaRica.FechaLocal(referencia.FechaHora);
                if (fecha < rango.Desde || fecha > rango.Hasta) continue;

                if (!paresPorFecha.TryGetValue(fecha, out var lista))
                {
                    lista = new List<(MarcaAsistencia?, MarcaAsistencia?)>();
                    paresPorFecha[fecha] = lista;
                }
                lista.Add(par);
            }

            for (var fecha = rango.Desde; fecha <= rango.Hasta; fecha = fecha.AddDays(1))
            {
                if (paresPorFecha.TryGetValue(fecha, out var paresDia) && paresDia.Count > 0)
                {
                    foreach (var par in paresDia)
                        filas.Add(CrearFila(empleado, calculo, fecha, par.Entrada, par.Salida));

                    continue;
                }

                if (!incluirDiasSinMarcas || fecha > hoy || fecha < calculo.FechaIngreso) continue;

                var esFeriado = feriados.Contains(fecha);
                var esLaboral = calculo.EsDiaLaboral(fecha);

                string estado;
                if (esFeriado) estado = "Feriado";
                else if (!esLaboral) estado = "NoLaboral";
                else if (fecha == hoy && !calculo.JornadaFinalizada(ahora)) estado = "EnCurso";
                else estado = "Ausente";

                filas.Add(new RegistroAsistenciaDto
                {
                    EmpleadoId = empleado.Id,
                    EmpleadoNombre = empleado.Nombre,
                    DepartamentoId = empleado.DepartamentoId,
                    DepartamentoNombre = empleado.DepartamentoNombre,
                    Fecha = fecha,
                    DiaSemana = HoraCostaRica.NombreDia(fecha),
                    HorarioEntrada = calculo.HoraEntrada.ToString("HH:mm"),
                    HorarioSalida = calculo.HoraSalida.ToString("HH:mm"),
                    Estado = estado
                });
            }

            return filas;
        }

        private static List<(MarcaAsistencia? Entrada, MarcaAsistencia? Salida)> EmparejarMarcas(
            IEnumerable<MarcaAsistencia> marcas)
        {
            var pares = new List<(MarcaAsistencia? Entrada, MarcaAsistencia? Salida)>();
            MarcaAsistencia? pendiente = null;

            foreach (var marca in marcas.OrderBy(m => m.FechaHora))
            {
                if (marca.TipoMarca.Equals(TiposMarca.Entrada, StringComparison.OrdinalIgnoreCase))
                {
                    if (pendiente != null) pares.Add((pendiente, null));
                    pendiente = marca;
                }
                else if (marca.TipoMarca.Equals(TiposMarca.Salida, StringComparison.OrdinalIgnoreCase))
                {
                    if (pendiente != null)
                    {
                        pares.Add((pendiente, marca));
                        pendiente = null;
                    }
                    else
                    {
                        // Salida sin entrada: se reporta como jornada incompleta.
                        pares.Add((null, marca));
                    }
                }
            }

            if (pendiente != null) pares.Add((pendiente, null));
            return pares;
        }

        private static RegistroAsistenciaDto CrearFila(
            EmpleadoResponseDto empleado,
            ContextoCalculo calculo,
            DateOnly fecha,
            MarcaAsistencia? entrada,
            MarcaAsistencia? salida)
        {
            var fila = new RegistroAsistenciaDto
            {
                EmpleadoId = empleado.Id,
                EmpleadoNombre = empleado.Nombre,
                DepartamentoId = empleado.DepartamentoId,
                DepartamentoNombre = empleado.DepartamentoNombre,
                Fecha = fecha,
                DiaSemana = HoraCostaRica.NombreDia(fecha),
                HorarioEntrada = calculo.HoraEntrada.ToString("HH:mm"),
                HorarioSalida = calculo.HoraSalida.ToString("HH:mm"),
                HoraEntrada = entrada == null
                    ? null
                    : DateTime.SpecifyKind(entrada.FechaHora, DateTimeKind.Utc),
                HoraSalida = salida == null
                    ? null
                    : DateTime.SpecifyKind(salida.FechaHora, DateTimeKind.Utc),
                EntradaId = entrada?.Id,
                SalidaId = salida?.Id
            };

            if (entrada != null)
            {
                fila.MinutosTardia = calculo.MinutosTardia(entrada.FechaHora);
                fila.EsTardia = fila.MinutosTardia > 0;
                if (fila.EsTardia)
                    fila.Observaciones.Add($"Entrada tardía: {fila.MinutosTardia} min.");
            }

            if (salida != null)
            {
                fila.MinutosSalidaAnticipada = calculo.MinutosSalidaAnticipada(salida.FechaHora);
                fila.EsSalidaAnticipada = fila.MinutosSalidaAnticipada > 0;
                if (fila.EsSalidaAnticipada)
                    fila.Observaciones.Add(
                        $"Salida anticipada: {fila.MinutosSalidaAnticipada} min.");
            }

            if (entrada != null && salida != null)
            {
                var horas = (salida.FechaHora - entrada.FechaHora).TotalHours;
                fila.HorasTrabajadas = Math.Round(horas > 0 ? (decimal)horas : 0m, 2);
                fila.Estado = "Completa";

                if (HoraCostaRica.FechaLocal(salida.FechaHora) != fecha)
                    fila.Observaciones.Add("La jornada cruza la medianoche.");
            }
            else if (entrada != null)
            {
                fila.Estado = "Incompleta";
                fila.Observaciones.Add("No se registró la salida.");
            }
            else
            {
                fila.Estado = "Incompleta";
                fila.Observaciones.Add("Salida sin entrada registrada.");
            }

            return fila;
        }

        private ResumenEmpleadoDto CalcularResumen(
            EmpleadoResponseDto empleado,
            List<MarcaAsistencia> marcas,
            RangoPeriodo rango,
            HashSet<DateOnly> feriados,
            List<DiaJustificadoDto> justificaciones)
        {
            var calculo = CrearContextoCalculo(empleado, feriados);
            var filas = ConstruirRegistrosDiarios(
                empleado,
                marcas,
                rango,
                feriados,
                incluirDiasSinMarcas: true);

            var ausencias = filas.Where(f => f.Estado == "Ausente").ToList();
            var ausenciasJustificadas = ausencias.Count(a =>
                justificaciones.Any(j => j.FechaInicio <= a.Fecha && a.Fecha <= j.FechaFin));
            var ausenciasInjustificadas = ausencias.Count - ausenciasJustificadas;

            var resumen = new ResumenEmpleadoDto
            {
                EmpleadoId = empleado.Id,
                EmpleadoNombre = empleado.Nombre,
                DepartamentoId = empleado.DepartamentoId,
                DepartamentoNombre = empleado.DepartamentoNombre,
                DiasLaborables = ContarDiasLaborables(calculo, rango),
                DiasLaborados = filas
                    .Where(f => f.HoraEntrada != null || f.HoraSalida != null)
                    .Select(f => f.Fecha)
                    .Distinct()
                    .Count(),
                Tardias = filas.Count(f => f.EsTardia),
                SalidasAnticipadas = filas.Count(f => f.EsSalidaAnticipada),
                AusenciasJustificadas = ausenciasJustificadas,
                AusenciasInjustificadas = ausenciasInjustificadas,
                JornadasIncompletas = filas.Count(f => f.Estado == "Incompleta"),
                HorasTrabajadas = Math.Round(filas.Sum(f => f.HorasTrabajadas), 2)
            };

            var jornadaProgramada = calculo.HorasJornadaProgramada();
            decimal ordinarias = 0;
            decimal extra = 0;

            foreach (var fila in filas.Where(f => f.HorasTrabajadas > 0))
            {
                if (calculo.EsDiaLaboral(fila.Fecha))
                {
                    ordinarias += Math.Min(fila.HorasTrabajadas, jornadaProgramada);
                    extra += Math.Max(0, fila.HorasTrabajadas - jornadaProgramada);
                }
                else
                {
                    // Trabajo en día no laboral o feriado: se reporta como
                    // información para el módulo de horas extras, sin aprobarlo.
                    extra += fila.HorasTrabajadas;
                }
            }

            resumen.HorasOrdinarias = Math.Round(ordinarias, 2);
            resumen.HorasExtraEstimadas = Math.Round(extra, 2);
            return resumen;
        }

        private static TotalesResumenDto CalcularTotales(List<ResumenEmpleadoDto> resumenes) => new()
        {
            DiasLaborables = resumenes.Sum(r => r.DiasLaborables),
            DiasLaborados = resumenes.Sum(r => r.DiasLaborados),
            Tardias = resumenes.Sum(r => r.Tardias),
            SalidasAnticipadas = resumenes.Sum(r => r.SalidasAnticipadas),
            AusenciasJustificadas = resumenes.Sum(r => r.AusenciasJustificadas),
            AusenciasInjustificadas = resumenes.Sum(r => r.AusenciasInjustificadas),
            JornadasIncompletas = resumenes.Sum(r => r.JornadasIncompletas),
            HorasTrabajadas = Math.Round(resumenes.Sum(r => r.HorasTrabajadas), 2),
            HorasOrdinarias = Math.Round(resumenes.Sum(r => r.HorasOrdinarias), 2),
            HorasExtraEstimadas = Math.Round(resumenes.Sum(r => r.HorasExtraEstimadas), 2)
        };

        private static int ContarDiasLaborables(ContextoCalculo calculo, RangoPeriodo rango)
        {
            var hoy = HoraCostaRica.HoyLocal();
            var limite = rango.Hasta < hoy ? rango.Hasta : hoy;
            var total = 0;

            for (var fecha = rango.Desde; fecha <= limite; fecha = fecha.AddDays(1))
            {
                if (calculo.EsDiaLaboral(fecha)) total++;
            }

            return total;
        }

        private static ContextoCalculo CrearContextoCalculo(
            EmpleadoResponseDto empleado,
            HashSet<DateOnly> feriados)
        {
            var horario = empleado.Horario ?? new HorarioEmpleado();
            var dias = (horario.DiasLaborales ?? new List<string>())
                .Select(HoraCostaRica.NormalizarDia)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .ToHashSet();

            if (dias.Count == 0)
                dias = DiasLaboralesDefecto.ToHashSet();

            return new ContextoCalculo
            {
                Feriados = feriados,
                HoraEntrada = HoraCostaRica.ParseHora(horario.HoraEntrada, HoraEntradaDefecto),
                HoraSalida = HoraCostaRica.ParseHora(horario.HoraSalida, HoraSalidaDefecto),
                DiasLaborales = dias,
                FechaIngreso = DateOnly.FromDateTime(empleado.FechaIngreso.Date)
            };
        }

        private static MarcaAsistenciaDto MapMarca(
            MarcaAsistencia marca,
            EmpleadoResponseDto empleado,
            HashSet<DateOnly> feriados)
        {
            var calculo = CrearContextoCalculo(empleado, feriados);
            var dto = new MarcaAsistenciaDto
            {
                Id = marca.Id ?? string.Empty,
                EmpleadoId = marca.EmpleadoId,
                EmpleadoNombre = empleado.Nombre,
                DepartamentoId = empleado.DepartamentoId,
                DepartamentoNombre = empleado.DepartamentoNombre,
                TipoMarca = marca.TipoMarca,
                FechaHora = DateTime.SpecifyKind(marca.FechaHora, DateTimeKind.Utc)
            };

            if (marca.TipoMarca.Equals(TiposMarca.Entrada, StringComparison.OrdinalIgnoreCase))
            {
                dto.MinutosDesviacion = calculo.MinutosTardia(marca.FechaHora);
                dto.EsTardia = dto.MinutosDesviacion > 0;
            }
            else
            {
                dto.MinutosDesviacion = calculo.MinutosSalidaAnticipada(marca.FechaHora);
                dto.EsSalidaAnticipada = dto.MinutosDesviacion > 0;
            }

            return dto;
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        private async Task<HashSet<DateOnly>> ObtenerFeriadosAsync()
        {
            var feriados = await _catalogoService.GetFeriadosAsync();
            return feriados
                .Select(f => DateOnly.FromDateTime(f.Fecha.Date))
                .ToHashSet();
        }

        private static (RangoPeriodo? Rango, string? Error) ResolverPeriodo(
            DateOnly? fechaInicio,
            DateOnly? fechaFin,
            int? mes,
            int? anio,
            DateOnly porDefectoDesde,
            DateOnly porDefectoHasta)
        {
            if (mes.HasValue || anio.HasValue)
            {
                if (!mes.HasValue || !anio.HasValue)
                    return (null, "Debe indicar mes y año juntos.");

                if (mes < 1 || mes > 12)
                    return (null, "El mes debe estar entre 1 y 12.");

                if (anio < 2000 || anio > 2100)
                    return (null, "El año debe estar entre 2000 y 2100.");

                var primero = new DateOnly(anio.Value, mes.Value, 1);
                return (new RangoPeriodo(primero, primero.AddMonths(1).AddDays(-1)), null);
            }

            DateOnly desde;
            DateOnly hasta;

            if (fechaInicio.HasValue && fechaFin.HasValue)
            {
                desde = fechaInicio.Value;
                hasta = fechaFin.Value;
            }
            else if (fechaInicio.HasValue)
            {
                desde = fechaInicio.Value;
                hasta = fechaInicio.Value;
            }
            else if (fechaFin.HasValue)
            {
                desde = fechaFin.Value;
                hasta = fechaFin.Value;
            }
            else
            {
                desde = porDefectoDesde;
                hasta = porDefectoHasta;
            }

            if (desde > hasta)
                return (null, "La fecha inicial no puede ser posterior a la fecha final.");

            return (new RangoPeriodo(desde, hasta), null);
        }

        private static bool TipoMarcaValido(string tipo) =>
            tipo.Equals(TiposMarca.Entrada, StringComparison.OrdinalIgnoreCase)
            || tipo.Equals(TiposMarca.Salida, StringComparison.OrdinalIgnoreCase);

        private sealed record RangoPeriodo(DateOnly Desde, DateOnly Hasta)
        {
            public DateTime DesdeUtc => HoraCostaRica.InicioDiaUtc(Desde);
            public DateTime HastaUtcExclusivo => HoraCostaRica.FinDiaUtcExclusivo(Hasta);
        }

        private sealed class ContextoCalculo
        {
            public required HashSet<DateOnly> Feriados { get; init; }
            public required TimeOnly HoraEntrada { get; init; }
            public required TimeOnly HoraSalida { get; init; }
            public required HashSet<string> DiasLaborales { get; init; }
            public required DateOnly FechaIngreso { get; init; }

            public bool EsJornadaNocturna => HoraSalida <= HoraEntrada;

            public bool EsDiaLaboral(DateOnly fecha)
            {
                if (fecha < FechaIngreso) return false;
                if (Feriados.Contains(fecha)) return false;

                var dia = HoraCostaRica.NormalizarDia(HoraCostaRica.NombreDia(fecha));
                return DiasLaborales.Contains(dia);
            }

            public bool JornadaFinalizada(DateTimeOffset ahora)
            {
                var hora = TimeOnly.FromDateTime(ahora.DateTime);
                if (!EsJornadaNocturna) return hora >= HoraSalida;
                return hora >= HoraSalida && hora < HoraEntrada;
            }

            public int MinutosTardia(DateTime entradaUtc)
            {
                var local = HoraCostaRica.ToLocal(entradaUtc);
                var fecha = DateOnly.FromDateTime(local.DateTime);
                if (!EsDiaLaboral(fecha)) return 0;

                var hora = TimeOnly.FromDateTime(local.DateTime);
                var minutos = hora.ToTimeSpan().TotalMinutes;
                var programados = HoraEntrada.ToTimeSpan().TotalMinutes;

                if (minutos <= programados + ToleranciaMinutos) return 0;
                return (int)Math.Ceiling(minutos - programados - ToleranciaMinutos);
            }

            public int MinutosSalidaAnticipada(DateTime salidaUtc)
            {
                var local = HoraCostaRica.ToLocal(salidaUtc);
                var fecha = DateOnly.FromDateTime(local.DateTime);
                var hora = TimeOnly.FromDateTime(local.DateTime);

                // En jornadas nocturnas, una salida de madrugada pertenece
                // al día laboral anterior.
                var fechaReferencia = EsJornadaNocturna && hora < HoraEntrada
                    ? fecha.AddDays(-1)
                    : fecha;

                if (!EsDiaLaboral(fechaReferencia)) return 0;

                var minutos = hora.ToTimeSpan().TotalMinutes;
                var programados = HoraSalida.ToTimeSpan().TotalMinutes;

                if (minutos >= programados - ToleranciaMinutos) return 0;
                return (int)Math.Ceiling(programados - minutos - ToleranciaMinutos);
            }

            public decimal HorasJornadaProgramada()
            {
                var horas = EsJornadaNocturna
                    ? (24 - HoraEntrada.ToTimeSpan().TotalHours) + HoraSalida.ToTimeSpan().TotalHours
                    : (HoraSalida - HoraEntrada).TotalHours;

                return (decimal)Math.Max(0, horas);
            }
        }
    }
}
