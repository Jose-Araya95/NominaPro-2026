using MongoDB.Bson;
using NominaPro.API.DTOs.Asistencia;
using NominaPro.API.DTOs.Empleados;
using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.Entities;
using NominaPro.API.Helpers;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Services
{
    public class SolicitudService : ISolicitudService
    {
        private const string RolRrhh = "RRHHNomina";
        private const string RolJefatura = "Jefatura";

        private readonly ISolicitudRepository _repo;
        private readonly IEmpleadoService _empleadoService;
        private readonly ICatalogoService _catalogoService;
        private readonly IAsistenciaService _asistenciaService;

        public SolicitudService(
            ISolicitudRepository repo,
            IEmpleadoService empleadoService,
            ICatalogoService catalogoService,
            IAsistenciaService asistenciaService)
        {
            _repo = repo;
            _empleadoService = empleadoService;
            _catalogoService = catalogoService;
            _asistenciaService = asistenciaService;
        }

        // ==================================================================
        // PERMISOS
        // ==================================================================

        public async Task<ResultadoSolicitud<PermisoResponseDto>> CrearPermisoAsync(
            UsuarioContexto contexto,
            CrearPermisoDto dto)
        {
            var empleadoRes = await ValidarEmpleadoSolicitanteAsync(contexto);
            if (!empleadoRes.Exito)
                return ResultadoSolicitud<PermisoResponseDto>.Falla(empleadoRes.Error!);

            var empleado = empleadoRes.Data!;

            if (!ObjectId.TryParse(dto.TipoPermisoId, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("El tipo de permiso seleccionado no es válido.");

            var tipos = await _catalogoService.GetTiposPermisoAsync();
            var tipoPermiso = tipos.FirstOrDefault(t => t.Id == dto.TipoPermisoId);
            if (tipoPermiso == null)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("El tipo de permiso seleccionado no existe.");

            var inicioUtc = HoraCostaRica.ToUtc(dto.FechaHoraInicio);
            var finUtc = HoraCostaRica.ToUtc(dto.FechaHoraFin);

            if (inicioUtc >= finUtc)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("La fecha/hora de fin debe ser posterior a la de inicio.");

            var traslapeError = await ValidarTraslapePermisoAsync(empleado.Id, inicioUtc, finUtc);
            if (traslapeError != null)
                return ResultadoSolicitud<PermisoResponseDto>.Falla(traslapeError);

            var ahora = HoraCostaRica.AhoraUtc();
            var entidad = new SolicitudPermiso
            {
                EmpleadoId = empleado.Id,
                TipoPermisoId = dto.TipoPermisoId,
                FechaHoraInicio = inicioUtc,
                FechaHoraFin = finUtc,
                Motivo = dto.Motivo.Trim(),
                ConGoceSalario = dto.ConGoceSalario,
                Estado = EstadosSolicitud.Pendiente,
                FechaCreacion = ahora,
                HistorialEstados = new List<HistorialEstadoSolicitud>
                {
                    CrearHistorial(null, EstadosSolicitud.Pendiente, contexto, empleado.Nombre, "Solicitud creada.")
                }
            };

            await _repo.CreatePermisoAsync(entidad);
            return ResultadoSolicitud<PermisoResponseDto>.Ok(await MapPermisoAsync(entidad));
        }

        public async Task<ResultadoSolicitud<List<PermisoResponseDto>>> GetPermisosAsync(
            UsuarioContexto contexto,
            PermisoFiltroDto filtro)
        {
            if (!string.IsNullOrWhiteSpace(filtro.Estado) && !EstadosSolicitud.Todos.Contains(filtro.Estado))
                return ResultadoSolicitud<List<PermisoResponseDto>>.Falla("El estado indicado no es válido.");

            if (filtro.FechaInicio.HasValue && filtro.FechaFin.HasValue && filtro.FechaInicio > filtro.FechaFin)
                return ResultadoSolicitud<List<PermisoResponseDto>>.Falla("La fecha de inicio no puede ser mayor a la fecha fin.");

            var alcance = await ResolverAlcanceEmpleadosAsync(contexto, filtro.EmpleadoId, null, filtro.SoloEquipo);
            if (!alcance.Exito)
                return alcance.Prohibido
                    ? ResultadoSolicitud<List<PermisoResponseDto>>.Prohibicion(alcance.Error!)
                    : ResultadoSolicitud<List<PermisoResponseDto>>.Falla(alcance.Error!);

            DateTime? desdeUtc = filtro.FechaInicio.HasValue ? HoraCostaRica.InicioDiaUtc(filtro.FechaInicio.Value) : null;
            DateTime? hastaUtc = filtro.FechaFin.HasValue ? HoraCostaRica.FinDiaUtcExclusivo(filtro.FechaFin.Value) : null;

            var lista = await _repo.GetPermisosAsync(
                alcance.Data!.Select(e => e.Id),
                desdeUtc,
                hastaUtc,
                filtro.Estado,
                filtro.TipoPermisoId);

            return ResultadoSolicitud<List<PermisoResponseDto>>.Ok(await MapPermisosAsync(lista));
        }

        public async Task<ResultadoSolicitud<PermisoResponseDto>> GetPermisoByIdAsync(
            UsuarioContexto contexto,
            string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Identificador de permiso inválido.");

            var entidad = await _repo.GetPermisoByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<PermisoResponseDto>.Ausente("Solicitud de permiso no encontrada.");

            var acceso = await PuedeVerEmpleadoAsync(contexto, entidad.EmpleadoId);
            if (!acceso.Exito)
                return ResultadoSolicitud<PermisoResponseDto>.Prohibicion(acceso.Error!);

            return ResultadoSolicitud<PermisoResponseDto>.Ok(await MapPermisoAsync(entidad));
        }

        public async Task<ResultadoSolicitud<PermisoResponseDto>> ActualizarPermisoAsync(
            UsuarioContexto contexto,
            string id,
            ActualizarPermisoDto dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Identificador de permiso inválido.");

            var entidad = await _repo.GetPermisoByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<PermisoResponseDto>.Ausente("Solicitud de permiso no encontrada.");

            if (entidad.EmpleadoId != contexto.EmpleadoId)
                return ResultadoSolicitud<PermisoResponseDto>.Prohibicion("Solo el colaborador solicitante puede editar esta solicitud.");

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Solo se pueden editar solicitudes en estado Pendiente.");

            if (!ObjectId.TryParse(dto.TipoPermisoId, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("El tipo de permiso seleccionado no es válido.");

            var tipos = await _catalogoService.GetTiposPermisoAsync();
            if (tipos.All(t => t.Id != dto.TipoPermisoId))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("El tipo de permiso seleccionado no existe.");

            var inicioUtc = HoraCostaRica.ToUtc(dto.FechaHoraInicio);
            var finUtc = HoraCostaRica.ToUtc(dto.FechaHoraFin);

            if (inicioUtc >= finUtc)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("La fecha/hora de fin debe ser posterior a la de inicio.");

            var traslapeError = await ValidarTraslapePermisoAsync(entidad.EmpleadoId, inicioUtc, finUtc, entidad.Id);
            if (traslapeError != null)
                return ResultadoSolicitud<PermisoResponseDto>.Falla(traslapeError);

            entidad.TipoPermisoId = dto.TipoPermisoId;
            entidad.FechaHoraInicio = inicioUtc;
            entidad.FechaHoraFin = finUtc;
            entidad.Motivo = dto.Motivo.Trim();
            entidad.ConGoceSalario = dto.ConGoceSalario;

            await _repo.UpdatePermisoAsync(entidad);
            return ResultadoSolicitud<PermisoResponseDto>.Ok(await MapPermisoAsync(entidad));
        }

        public async Task<ResultadoSolicitud<PermisoResponseDto>> CancelarPermisoAsync(
            UsuarioContexto contexto,
            string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Identificador de permiso inválido.");

            var entidad = await _repo.GetPermisoByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<PermisoResponseDto>.Ausente("Solicitud de permiso no encontrada.");

            if (entidad.EmpleadoId != contexto.EmpleadoId)
                return ResultadoSolicitud<PermisoResponseDto>.Prohibicion("Solo el colaborador solicitante puede cancelar su solicitud.");

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Solo se pueden cancelar solicitudes en estado Pendiente.");

            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Cancelada;
            entidad.FechaResolucion = HoraCostaRica.AhoraUtc();
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Cancelada, contexto, contexto.Nombre ?? "Solicitante", "Cancelada por el colaborador."));

            await _repo.UpdatePermisoAsync(entidad);
            return ResultadoSolicitud<PermisoResponseDto>.Ok(await MapPermisoAsync(entidad));
        }

        public async Task<ResultadoSolicitud<PermisoResponseDto>> AprobarPermisoAsync(
            UsuarioContexto contexto,
            string id,
            ResolucionSolicitudDto? dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Identificador de permiso inválido.");

            var entidad = await _repo.GetPermisoByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<PermisoResponseDto>.Ausente("Solicitud de permiso no encontrada.");

            var permisoResolver = await PuedeResolverSolicitudAsync(contexto, entidad.EmpleadoId);
            if (!permisoResolver.Exito)
                return ResultadoSolicitud<PermisoResponseDto>.Prohibicion(permisoResolver.Error!);

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Solo se pueden aprobar solicitudes en estado Pendiente.");

            var traslapeError = await ValidarTraslapePermisoAsync(entidad.EmpleadoId, entidad.FechaHoraInicio, entidad.FechaHoraFin, entidad.Id);
            if (traslapeError != null)
                return ResultadoSolicitud<PermisoResponseDto>.Falla(traslapeError);

            var ahora = HoraCostaRica.AhoraUtc();
            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Aprobada;
            entidad.AprobadorId = contexto.EmpleadoId ?? contexto.UsuarioId;
            entidad.Observacion = string.IsNullOrWhiteSpace(dto?.Observacion) ? null : dto.Observacion.Trim();
            entidad.FechaResolucion = ahora;
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Aprobada, contexto, contexto.Nombre ?? "Aprobador", entidad.Observacion));

            await _repo.UpdatePermisoAsync(entidad);
            return ResultadoSolicitud<PermisoResponseDto>.Ok(await MapPermisoAsync(entidad));
        }

        public async Task<ResultadoSolicitud<PermisoResponseDto>> RechazarPermisoAsync(
            UsuarioContexto contexto,
            string id,
            ResolucionSolicitudDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto?.Observacion))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("La observación es obligatoria al rechazar una solicitud.");

            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Identificador de permiso inválido.");

            var entidad = await _repo.GetPermisoByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<PermisoResponseDto>.Ausente("Solicitud de permiso no encontrada.");

            var permisoResolver = await PuedeResolverSolicitudAsync(contexto, entidad.EmpleadoId);
            if (!permisoResolver.Exito)
                return ResultadoSolicitud<PermisoResponseDto>.Prohibicion(permisoResolver.Error!);

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<PermisoResponseDto>.Falla("Solo se pueden rechazar solicitudes en estado Pendiente.");

            var ahora = HoraCostaRica.AhoraUtc();
            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Rechazada;
            entidad.AprobadorId = contexto.EmpleadoId ?? contexto.UsuarioId;
            entidad.Observacion = dto.Observacion.Trim();
            entidad.FechaResolucion = ahora;
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Rechazada, contexto, contexto.Nombre ?? "Aprobador", entidad.Observacion));

            await _repo.UpdatePermisoAsync(entidad);
            return ResultadoSolicitud<PermisoResponseDto>.Ok(await MapPermisoAsync(entidad));
        }

        // ==================================================================
        // VACACIONES
        // ==================================================================

        public async Task<ResultadoSolicitud<VacacionResponseDto>> CrearVacacionAsync(
            UsuarioContexto contexto,
            CrearVacacionDto dto)
        {
            var empleadoRes = await ValidarEmpleadoSolicitanteAsync(contexto);
            if (!empleadoRes.Exito)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(empleadoRes.Error!);

            var empleado = empleadoRes.Data!;

            if (dto.FechaInicio > dto.FechaFin)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("La fecha de inicio no puede ser mayor a la fecha fin.");

            var feriados = await ObtenerFeriadosAsync();
            var diasHabiles = ContarDiasHabilesVacacion(empleado, dto.FechaInicio, dto.FechaFin, feriados);
            if (diasHabiles <= 0)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("El rango seleccionado no contiene días hábiles según su horario y feriados.");

            var inicioUtc = HoraCostaRica.InicioDiaUtc(dto.FechaInicio);
            var finUtc = HoraCostaRica.FinDiaUtcExclusivo(dto.FechaFin).AddTicks(-1);

            var traslapeError = await ValidarTraslapeVacacionAsync(empleado.Id, dto.FechaInicio, dto.FechaFin);
            if (traslapeError != null)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(traslapeError);

            var saldo = await CalcularSaldoVacacionesInternoAsync(empleado);
            if (diasHabiles > saldo.SaldoDisponible)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(
                    $"Saldo insuficiente. Días solicitados: {diasHabiles}, saldo disponible: {saldo.SaldoDisponible}.");

            var ahora = HoraCostaRica.AhoraUtc();
            var entidad = new SolicitudVacacion
            {
                EmpleadoId = empleado.Id,
                FechaInicio = inicioUtc,
                FechaFin = finUtc,
                DiasSolicitados = diasHabiles,
                Estado = EstadosSolicitud.Pendiente,
                FechaCreacion = ahora,
                HistorialEstados = new List<HistorialEstadoSolicitud>
                {
                    CrearHistorial(null, EstadosSolicitud.Pendiente, contexto, empleado.Nombre, "Solicitud creada.")
                }
            };

            await _repo.CreateVacacionAsync(entidad);
            return ResultadoSolicitud<VacacionResponseDto>.Ok(await MapVacacionAsync(entidad));
        }

        public async Task<ResultadoSolicitud<List<VacacionResponseDto>>> GetVacacionesAsync(
            UsuarioContexto contexto,
            VacacionFiltroDto filtro)
        {
            if (!string.IsNullOrWhiteSpace(filtro.Estado) && !EstadosSolicitud.Todos.Contains(filtro.Estado))
                return ResultadoSolicitud<List<VacacionResponseDto>>.Falla("El estado indicado no es válido.");

            if (filtro.FechaInicio.HasValue && filtro.FechaFin.HasValue && filtro.FechaInicio > filtro.FechaFin)
                return ResultadoSolicitud<List<VacacionResponseDto>>.Falla("La fecha de inicio no puede ser mayor a la fecha fin.");

            var alcance = await ResolverAlcanceEmpleadosAsync(contexto, filtro.EmpleadoId, null, filtro.SoloEquipo);
            if (!alcance.Exito)
                return alcance.Prohibido
                    ? ResultadoSolicitud<List<VacacionResponseDto>>.Prohibicion(alcance.Error!)
                    : ResultadoSolicitud<List<VacacionResponseDto>>.Falla(alcance.Error!);

            DateTime? desdeUtc = filtro.FechaInicio.HasValue ? HoraCostaRica.InicioDiaUtc(filtro.FechaInicio.Value) : null;
            DateTime? hastaUtc = filtro.FechaFin.HasValue ? HoraCostaRica.FinDiaUtcExclusivo(filtro.FechaFin.Value) : null;

            var lista = await _repo.GetVacacionesAsync(
                alcance.Data!.Select(e => e.Id),
                desdeUtc,
                hastaUtc,
                filtro.Estado);

            return ResultadoSolicitud<List<VacacionResponseDto>>.Ok(await MapVacacionesAsync(lista));
        }

        public async Task<ResultadoSolicitud<VacacionResponseDto>> GetVacacionByIdAsync(
            UsuarioContexto contexto,
            string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Identificador de vacaciones inválido.");

            var entidad = await _repo.GetVacacionByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<VacacionResponseDto>.Ausente("Solicitud de vacaciones no encontrada.");

            var acceso = await PuedeVerEmpleadoAsync(contexto, entidad.EmpleadoId);
            if (!acceso.Exito)
                return ResultadoSolicitud<VacacionResponseDto>.Prohibicion(acceso.Error!);

            return ResultadoSolicitud<VacacionResponseDto>.Ok(await MapVacacionAsync(entidad));
        }

        public async Task<ResultadoSolicitud<VacacionResponseDto>> ActualizarVacacionAsync(
            UsuarioContexto contexto,
            string id,
            ActualizarVacacionDto dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Identificador de vacaciones inválido.");

            var entidad = await _repo.GetVacacionByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<VacacionResponseDto>.Ausente("Solicitud de vacaciones no encontrada.");

            if (entidad.EmpleadoId != contexto.EmpleadoId)
                return ResultadoSolicitud<VacacionResponseDto>.Prohibicion("Solo el colaborador solicitante puede editar esta solicitud.");

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Solo se pueden editar solicitudes en estado Pendiente.");

            if (dto.FechaInicio > dto.FechaFin)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("La fecha de inicio no puede ser mayor a la fecha fin.");

            var empleado = await _empleadoService.GetByIdAsync(entidad.EmpleadoId);
            if (empleado == null)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Empleado no encontrado.");

            var feriados = await ObtenerFeriadosAsync();
            var diasHabiles = ContarDiasHabilesVacacion(empleado, dto.FechaInicio, dto.FechaFin, feriados);
            if (diasHabiles <= 0)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("El rango seleccionado no contiene días hábiles.");

            var traslapeError = await ValidarTraslapeVacacionAsync(entidad.EmpleadoId, dto.FechaInicio, dto.FechaFin, entidad.Id);
            if (traslapeError != null)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(traslapeError);

            var saldo = await CalcularSaldoVacacionesInternoAsync(empleado, excluirSolicitudId: entidad.Id);
            if (diasHabiles > saldo.SaldoDisponible)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(
                    $"Saldo insuficiente. Días solicitados: {diasHabiles}, saldo disponible: {saldo.SaldoDisponible}.");

            entidad.FechaInicio = HoraCostaRica.InicioDiaUtc(dto.FechaInicio);
            entidad.FechaFin = HoraCostaRica.FinDiaUtcExclusivo(dto.FechaFin).AddTicks(-1);
            entidad.DiasSolicitados = diasHabiles;

            await _repo.UpdateVacacionAsync(entidad);
            return ResultadoSolicitud<VacacionResponseDto>.Ok(await MapVacacionAsync(entidad));
        }

        public async Task<ResultadoSolicitud<VacacionResponseDto>> CancelarVacacionAsync(
            UsuarioContexto contexto,
            string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Identificador de vacaciones inválido.");

            var entidad = await _repo.GetVacacionByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<VacacionResponseDto>.Ausente("Solicitud de vacaciones no encontrada.");

            if (entidad.EmpleadoId != contexto.EmpleadoId)
                return ResultadoSolicitud<VacacionResponseDto>.Prohibicion("Solo el colaborador solicitante puede cancelar su solicitud.");

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Solo se pueden cancelar solicitudes en estado Pendiente.");

            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Cancelada;
            entidad.FechaResolucion = HoraCostaRica.AhoraUtc();
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Cancelada, contexto, contexto.Nombre ?? "Solicitante", "Cancelada por el colaborador."));

            await _repo.UpdateVacacionAsync(entidad);
            return ResultadoSolicitud<VacacionResponseDto>.Ok(await MapVacacionAsync(entidad));
        }

        public async Task<ResultadoSolicitud<VacacionResponseDto>> AprobarVacacionAsync(
            UsuarioContexto contexto,
            string id,
            ResolucionSolicitudDto? dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Identificador de vacaciones inválido.");

            var entidad = await _repo.GetVacacionByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<VacacionResponseDto>.Ausente("Solicitud de vacaciones no encontrada.");

            var permisoResolver = await PuedeResolverSolicitudAsync(contexto, entidad.EmpleadoId);
            if (!permisoResolver.Exito)
                return ResultadoSolicitud<VacacionResponseDto>.Prohibicion(permisoResolver.Error!);

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Solo se pueden aprobar solicitudes en estado Pendiente.");

            var empleado = await _empleadoService.GetByIdAsync(entidad.EmpleadoId);
            if (empleado == null)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Empleado no encontrado.");

            var fechaInicio = HoraCostaRica.FechaLocal(entidad.FechaInicio);
            var fechaFin = HoraCostaRica.FechaLocal(entidad.FechaFin);
            var traslapeError = await ValidarTraslapeVacacionAsync(entidad.EmpleadoId, fechaInicio, fechaFin, entidad.Id);
            if (traslapeError != null)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(traslapeError);

            var saldo = await CalcularSaldoVacacionesInternoAsync(empleado, excluirSolicitudId: entidad.Id);
            if (entidad.DiasSolicitados > saldo.SaldoDisponible)
                return ResultadoSolicitud<VacacionResponseDto>.Falla(
                    $"El colaborador no cuenta con saldo suficiente ({saldo.SaldoDisponible} días disponibles).");

            var ahora = HoraCostaRica.AhoraUtc();
            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Aprobada;
            entidad.AprobadorId = contexto.EmpleadoId ?? contexto.UsuarioId;
            entidad.Observacion = string.IsNullOrWhiteSpace(dto?.Observacion) ? null : dto.Observacion.Trim();
            entidad.FechaResolucion = ahora;
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Aprobada, contexto, contexto.Nombre ?? "Aprobador", entidad.Observacion));

            await _repo.UpdateVacacionAsync(entidad);

            // Registrar movimiento de disfrute para descontar del saldo
            await _repo.CreateMovimientoVacacionAsync(new MovimientoVacacion
            {
                EmpleadoId = entidad.EmpleadoId,
                TipoMovimiento = TiposMovimientoVacacion.Disfrutado,
                Dias = entidad.DiasSolicitados,
                Fecha = ahora,
                SolicitudId = entidad.Id,
                Descripcion = $"Vacaciones aprobadas del {fechaInicio:dd/MM/yyyy} al {fechaFin:dd/MM/yyyy}"
            });

            return ResultadoSolicitud<VacacionResponseDto>.Ok(await MapVacacionAsync(entidad));
        }

        public async Task<ResultadoSolicitud<VacacionResponseDto>> RechazarVacacionAsync(
            UsuarioContexto contexto,
            string id,
            ResolucionSolicitudDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto?.Observacion))
                return ResultadoSolicitud<VacacionResponseDto>.Falla("La observación es obligatoria al rechazar una solicitud.");

            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Identificador de vacaciones inválido.");

            var entidad = await _repo.GetVacacionByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<VacacionResponseDto>.Ausente("Solicitud de vacaciones no encontrada.");

            var permisoResolver = await PuedeResolverSolicitudAsync(contexto, entidad.EmpleadoId);
            if (!permisoResolver.Exito)
                return ResultadoSolicitud<VacacionResponseDto>.Prohibicion(permisoResolver.Error!);

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<VacacionResponseDto>.Falla("Solo se pueden rechazar solicitudes en estado Pendiente.");

            var ahora = HoraCostaRica.AhoraUtc();
            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Rechazada;
            entidad.AprobadorId = contexto.EmpleadoId ?? contexto.UsuarioId;
            entidad.Observacion = dto.Observacion.Trim();
            entidad.FechaResolucion = ahora;
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Rechazada, contexto, contexto.Nombre ?? "Aprobador", entidad.Observacion));

            await _repo.UpdateVacacionAsync(entidad);
            return ResultadoSolicitud<VacacionResponseDto>.Ok(await MapVacacionAsync(entidad));
        }

        public async Task<ResultadoSolicitud<SaldoVacacionesDto>> GetSaldoVacacionesAsync(
            UsuarioContexto contexto,
            string empleadoId)
        {
            if (!ObjectId.TryParse(empleadoId, out _))
                return ResultadoSolicitud<SaldoVacacionesDto>.Falla("Identificador de empleado inválido.");

            var acceso = await PuedeVerEmpleadoAsync(contexto, empleadoId);
            if (!acceso.Exito)
                return ResultadoSolicitud<SaldoVacacionesDto>.Prohibicion(acceso.Error!);

            var empleado = await _empleadoService.GetByIdAsync(empleadoId);
            if (empleado == null)
                return ResultadoSolicitud<SaldoVacacionesDto>.Ausente("Empleado no encontrado.");

            var saldo = await CalcularSaldoVacacionesInternoAsync(empleado);
            return ResultadoSolicitud<SaldoVacacionesDto>.Ok(saldo);
        }

        public async Task<ResultadoSolicitud<List<MovimientoVacacionDto>>> GetMovimientosVacacionesAsync(
            UsuarioContexto contexto,
            string empleadoId)
        {
            if (!ObjectId.TryParse(empleadoId, out _))
                return ResultadoSolicitud<List<MovimientoVacacionDto>>.Falla("Identificador de empleado inválido.");

            var acceso = await PuedeVerEmpleadoAsync(contexto, empleadoId);
            if (!acceso.Exito)
                return ResultadoSolicitud<List<MovimientoVacacionDto>>.Prohibicion(acceso.Error!);

            var empleado = await _empleadoService.GetByIdAsync(empleadoId);
            if (empleado == null)
                return ResultadoSolicitud<List<MovimientoVacacionDto>>.Ausente("Empleado no encontrado.");

            var saldo = await CalcularSaldoVacacionesInternoAsync(empleado);
            var movimientos = await _repo.GetMovimientosVacacionesAsync(empleadoId);

            var lista = movimientos.Select(m => new MovimientoVacacionDto
            {
                Id = m.Id ?? string.Empty,
                EmpleadoId = m.EmpleadoId,
                TipoMovimiento = m.TipoMovimiento,
                Dias = m.Dias,
                Fecha = m.Fecha,
                SolicitudId = m.SolicitudId,
                Descripcion = m.Descripcion
            }).ToList();

            // Incluir el cálculo proporcional acumulado desde fechaIngreso como referencia visible
            var acumuladosManuales = movimientos
                .Where(m => m.TipoMovimiento == TiposMovimientoVacacion.Acumulado)
                .Sum(m => m.Dias);
            var acumuladoPorTiempo = Math.Round(saldo.DiasAcumulados - acumuladosManuales, 2);

            if (acumuladoPorTiempo > 0)
            {
                lista.Add(new MovimientoVacacionDto
                {
                    Id = "acumulado-tiempo",
                    EmpleadoId = empleadoId,
                    TipoMovimiento = TiposMovimientoVacacion.Acumulado,
                    Dias = acumuladoPorTiempo,
                    Fecha = HoraCostaRica.AhoraUtc(),
                    Descripcion = $"Acumulación proporcional por antigüedad ({saldo.SemanasLaboradas} semanas laboradas)"
                });
            }

            return ResultadoSolicitud<List<MovimientoVacacionDto>>.Ok(
                lista.OrderByDescending(m => m.Fecha).ToList());
        }

        // ==================================================================
        // HORAS EXTRAS
        // ==================================================================

        public async Task<ResultadoSolicitud<HoraExtraResponseDto>> CrearHoraExtraAsync(
            UsuarioContexto contexto,
            CrearHoraExtraDto dto)
        {
            var empleadoRes = await ValidarEmpleadoSolicitanteAsync(contexto);
            if (!empleadoRes.Exito)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla(empleadoRes.Error!);

            var empleado = empleadoRes.Data!;

            if (!ObjectId.TryParse(dto.TipoHoraExtraId, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("El tipo de hora extra seleccionado no es válido.");

            var tipos = await _catalogoService.GetTiposHoraExtraAsync();
            var tipoHoraExtra = tipos.FirstOrDefault(t => t.Id == dto.TipoHoraExtraId);
            if (tipoHoraExtra == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("El tipo de hora extra seleccionado no existe.");

            var validacion = await ValidarYCalcularHoraExtraAsync(contexto, empleado, dto, tipoHoraExtra, excluirId: null);
            if (!validacion.Exito)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla(validacion.Error!);

            var ahora = HoraCostaRica.AhoraUtc();
            var entidad = new SolicitudHoraExtra
            {
                EmpleadoId = empleado.Id,
                Fecha = HoraCostaRica.InicioDiaUtc(dto.Fecha),
                HoraInicio = dto.HoraInicio.Trim(),
                HoraFin = dto.HoraFin.Trim(),
                TipoHoraExtraId = dto.TipoHoraExtraId,
                Justificacion = dto.Justificacion.Trim(),
                Estado = EstadosSolicitud.Pendiente,
                HorasValidadas = validacion.Data.HorasValidadas,
                MontoCalculado = validacion.Data.MontoCalculado,
                FechaCreacion = ahora,
                HistorialEstados = new List<HistorialEstadoSolicitud>
                {
                    CrearHistorial(null, EstadosSolicitud.Pendiente, contexto, empleado.Nombre, "Solicitud creada.")
                }
            };

            await _repo.CreateHoraExtraAsync(entidad);
            return ResultadoSolicitud<HoraExtraResponseDto>.Ok(await MapHoraExtraAsync(entidad));
        }

        public async Task<ResultadoSolicitud<List<HoraExtraResponseDto>>> GetHorasExtrasAsync(
            UsuarioContexto contexto,
            HoraExtraFiltroDto filtro)
        {
            if (!string.IsNullOrWhiteSpace(filtro.Estado) && !EstadosSolicitud.Todos.Contains(filtro.Estado))
                return ResultadoSolicitud<List<HoraExtraResponseDto>>.Falla("El estado indicado no es válido.");

            if (filtro.FechaInicio.HasValue && filtro.FechaFin.HasValue && filtro.FechaInicio > filtro.FechaFin)
                return ResultadoSolicitud<List<HoraExtraResponseDto>>.Falla("La fecha de inicio no puede ser mayor a la fecha fin.");

            var alcance = await ResolverAlcanceEmpleadosAsync(contexto, filtro.EmpleadoId, filtro.DepartamentoId, filtro.SoloEquipo);
            if (!alcance.Exito)
                return alcance.Prohibido
                    ? ResultadoSolicitud<List<HoraExtraResponseDto>>.Prohibicion(alcance.Error!)
                    : ResultadoSolicitud<List<HoraExtraResponseDto>>.Falla(alcance.Error!);

            DateTime? desdeUtc = filtro.FechaInicio.HasValue ? HoraCostaRica.InicioDiaUtc(filtro.FechaInicio.Value) : null;
            DateTime? hastaUtc = filtro.FechaFin.HasValue ? HoraCostaRica.FinDiaUtcExclusivo(filtro.FechaFin.Value) : null;

            var lista = await _repo.GetHorasExtrasAsync(
                alcance.Data!.Select(e => e.Id),
                desdeUtc,
                hastaUtc,
                filtro.Estado,
                filtro.TipoHoraExtraId);

            return ResultadoSolicitud<List<HoraExtraResponseDto>>.Ok(await MapHorasExtrasAsync(lista));
        }

        public async Task<ResultadoSolicitud<HoraExtraResponseDto>> GetHoraExtraByIdAsync(
            UsuarioContexto contexto,
            string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Identificador de hora extra inválido.");

            var entidad = await _repo.GetHoraExtraByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Ausente("Solicitud de horas extras no encontrada.");

            var acceso = await PuedeVerEmpleadoAsync(contexto, entidad.EmpleadoId);
            if (!acceso.Exito)
                return ResultadoSolicitud<HoraExtraResponseDto>.Prohibicion(acceso.Error!);

            return ResultadoSolicitud<HoraExtraResponseDto>.Ok(await MapHoraExtraAsync(entidad));
        }

        public async Task<ResultadoSolicitud<HoraExtraResponseDto>> ActualizarHoraExtraAsync(
            UsuarioContexto contexto,
            string id,
            ActualizarHoraExtraDto dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Identificador de hora extra inválido.");

            var entidad = await _repo.GetHoraExtraByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Ausente("Solicitud de horas extras no encontrada.");

            if (entidad.EmpleadoId != contexto.EmpleadoId)
                return ResultadoSolicitud<HoraExtraResponseDto>.Prohibicion("Solo el colaborador solicitante puede editar esta solicitud.");

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Solo se pueden editar solicitudes en estado Pendiente.");

            if (!ObjectId.TryParse(dto.TipoHoraExtraId, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("El tipo de hora extra seleccionado no es válido.");

            var tipos = await _catalogoService.GetTiposHoraExtraAsync();
            var tipoHoraExtra = tipos.FirstOrDefault(t => t.Id == dto.TipoHoraExtraId);
            if (tipoHoraExtra == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("El tipo de hora extra seleccionado no existe.");

            var empleado = await _empleadoService.GetByIdAsync(entidad.EmpleadoId);
            if (empleado == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Empleado no encontrado.");

            var validacion = await ValidarYCalcularHoraExtraAsync(contexto, empleado, dto, tipoHoraExtra, excluirId: entidad.Id);
            if (!validacion.Exito)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla(validacion.Error!);

            entidad.Fecha = HoraCostaRica.InicioDiaUtc(dto.Fecha);
            entidad.HoraInicio = dto.HoraInicio.Trim();
            entidad.HoraFin = dto.HoraFin.Trim();
            entidad.TipoHoraExtraId = dto.TipoHoraExtraId;
            entidad.Justificacion = dto.Justificacion.Trim();
            entidad.HorasValidadas = validacion.Data.HorasValidadas;
            entidad.MontoCalculado = validacion.Data.MontoCalculado;

            await _repo.UpdateHoraExtraAsync(entidad);
            return ResultadoSolicitud<HoraExtraResponseDto>.Ok(await MapHoraExtraAsync(entidad));
        }

        public async Task<ResultadoSolicitud<HoraExtraResponseDto>> CancelarHoraExtraAsync(
            UsuarioContexto contexto,
            string id)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Identificador de hora extra inválido.");

            var entidad = await _repo.GetHoraExtraByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Ausente("Solicitud de horas extras no encontrada.");

            if (entidad.EmpleadoId != contexto.EmpleadoId)
                return ResultadoSolicitud<HoraExtraResponseDto>.Prohibicion("Solo el colaborador solicitante puede cancelar su solicitud.");

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Solo se pueden cancelar solicitudes en estado Pendiente.");

            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Cancelada;
            entidad.FechaResolucion = HoraCostaRica.AhoraUtc();
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Cancelada, contexto, contexto.Nombre ?? "Solicitante", "Cancelada por el colaborador."));

            await _repo.UpdateHoraExtraAsync(entidad);
            return ResultadoSolicitud<HoraExtraResponseDto>.Ok(await MapHoraExtraAsync(entidad));
        }

        public async Task<ResultadoSolicitud<HoraExtraResponseDto>> AprobarHoraExtraAsync(
            UsuarioContexto contexto,
            string id,
            ResolucionSolicitudDto? dto)
        {
            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Identificador de hora extra inválido.");

            var entidad = await _repo.GetHoraExtraByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Ausente("Solicitud de horas extras no encontrada.");

            var permisoResolver = await PuedeResolverSolicitudAsync(contexto, entidad.EmpleadoId);
            if (!permisoResolver.Exito)
                return ResultadoSolicitud<HoraExtraResponseDto>.Prohibicion(permisoResolver.Error!);

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Solo se pueden aprobar solicitudes en estado Pendiente.");

            var ahora = HoraCostaRica.AhoraUtc();
            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Aprobada;
            entidad.AprobadorId = contexto.EmpleadoId ?? contexto.UsuarioId;
            entidad.Observacion = string.IsNullOrWhiteSpace(dto?.Observacion) ? null : dto.Observacion.Trim();
            entidad.FechaResolucion = ahora;
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Aprobada, contexto, contexto.Nombre ?? "Aprobador", entidad.Observacion));

            await _repo.UpdateHoraExtraAsync(entidad);
            return ResultadoSolicitud<HoraExtraResponseDto>.Ok(await MapHoraExtraAsync(entidad));
        }

        public async Task<ResultadoSolicitud<HoraExtraResponseDto>> RechazarHoraExtraAsync(
            UsuarioContexto contexto,
            string id,
            ResolucionSolicitudDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto?.Observacion))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("La observación es obligatoria al rechazar una solicitud.");

            if (!ObjectId.TryParse(id, out _))
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Identificador de hora extra inválido.");

            var entidad = await _repo.GetHoraExtraByIdAsync(id);
            if (entidad == null)
                return ResultadoSolicitud<HoraExtraResponseDto>.Ausente("Solicitud de horas extras no encontrada.");

            var permisoResolver = await PuedeResolverSolicitudAsync(contexto, entidad.EmpleadoId);
            if (!permisoResolver.Exito)
                return ResultadoSolicitud<HoraExtraResponseDto>.Prohibicion(permisoResolver.Error!);

            if (entidad.Estado != EstadosSolicitud.Pendiente)
                return ResultadoSolicitud<HoraExtraResponseDto>.Falla("Solo se pueden rechazar solicitudes en estado Pendiente.");

            var ahora = HoraCostaRica.AhoraUtc();
            var anterior = entidad.Estado;
            entidad.Estado = EstadosSolicitud.Rechazada;
            entidad.AprobadorId = contexto.EmpleadoId ?? contexto.UsuarioId;
            entidad.Observacion = dto.Observacion.Trim();
            entidad.FechaResolucion = ahora;
            entidad.HistorialEstados.Add(
                CrearHistorial(anterior, EstadosSolicitud.Rechazada, contexto, contexto.Nombre ?? "Aprobador", entidad.Observacion));

            await _repo.UpdateHoraExtraAsync(entidad);
            return ResultadoSolicitud<HoraExtraResponseDto>.Ok(await MapHoraExtraAsync(entidad));
        }

        public async Task<ResultadoSolicitud<ReporteHorasExtrasDto>> GetReporteHorasExtrasAsync(
            UsuarioContexto contexto,
            HoraExtraFiltroDto filtro)
        {
            var hoy = HoraCostaRica.HoyLocal();
            var desde = filtro.FechaInicio ?? new DateOnly(hoy.Year, hoy.Month, 1);
            var hasta = filtro.FechaFin ?? hoy;

            if (desde > hasta)
                return ResultadoSolicitud<ReporteHorasExtrasDto>.Falla("La fecha de inicio no puede ser mayor a la fecha fin.");

            var alcance = await ResolverAlcanceEmpleadosAsync(contexto, filtro.EmpleadoId, filtro.DepartamentoId, filtro.SoloEquipo);
            if (!alcance.Exito)
                return alcance.Prohibido
                    ? ResultadoSolicitud<ReporteHorasExtrasDto>.Prohibicion(alcance.Error!)
                    : ResultadoSolicitud<ReporteHorasExtrasDto>.Falla(alcance.Error!);

            var empleados = alcance.Data!;
            var empleadosMap = empleados.ToDictionary(e => e.Id);

            var solicitudes = await _repo.GetHorasExtrasAsync(
                empleados.Select(e => e.Id),
                HoraCostaRica.InicioDiaUtc(desde),
                HoraCostaRica.FinDiaUtcExclusivo(hasta),
                filtro.Estado,
                filtro.TipoHoraExtraId);

            var porEmpleado = solicitudes
                .GroupBy(s => s.EmpleadoId)
                .Select(g =>
                {
                    empleadosMap.TryGetValue(g.Key, out var emp);
                    var aprobadas = g.Where(x => x.Estado == EstadosSolicitud.Aprobada).ToList();
                    return new ReporteHoraExtraEmpleadoDto
                    {
                        EmpleadoId = g.Key,
                        EmpleadoNombre = emp?.Nombre ?? "Empleado",
                        DepartamentoId = emp?.DepartamentoId ?? string.Empty,
                        DepartamentoNombre = emp?.DepartamentoNombre ?? string.Empty,
                        CantidadSolicitudes = g.Count(),
                        Aprobadas = aprobadas.Count,
                        Pendientes = g.Count(x => x.Estado == EstadosSolicitud.Pendiente),
                        Rechazadas = g.Count(x => x.Estado == EstadosSolicitud.Rechazada),
                        TotalHorasValidadas = Math.Round(aprobadas.Sum(x => x.HorasValidadas), 2),
                        TotalMontoAprobado = Math.Round(aprobadas.Sum(x => x.MontoCalculado), 2)
                    };
                })
                .OrderBy(r => r.DepartamentoNombre)
                .ThenBy(r => r.EmpleadoNombre)
                .ToList();

            return ResultadoSolicitud<ReporteHorasExtrasDto>.Ok(new ReporteHorasExtrasDto
            {
                Desde = desde,
                Hasta = hasta,
                TotalSolicitudes = solicitudes.Count,
                TotalHoras = Math.Round(porEmpleado.Sum(x => x.TotalHorasValidadas), 2),
                TotalMonto = Math.Round(porEmpleado.Sum(x => x.TotalMontoAprobado), 2),
                PorEmpleado = porEmpleado
            });
        }

        // ==================================================================
        // HELPERS DE NEGOCIO Y VALIDACIONES
        // ==================================================================

        private async Task<ResultadoSolicitud<EmpleadoResponseDto>> ValidarEmpleadoSolicitanteAsync(UsuarioContexto contexto)
        {
            if (string.IsNullOrWhiteSpace(contexto.EmpleadoId))
                return ResultadoSolicitud<EmpleadoResponseDto>.Falla("El usuario autenticado no tiene un empleado asociado.");

            var empleado = await _empleadoService.GetByIdAsync(contexto.EmpleadoId);
            if (empleado == null)
                return ResultadoSolicitud<EmpleadoResponseDto>.Falla("Empleado no encontrado.");

            if (!empleado.Activo)
                return ResultadoSolicitud<EmpleadoResponseDto>.Falla("Un empleado inactivo no puede registrar solicitudes.");

            return ResultadoSolicitud<EmpleadoResponseDto>.Ok(empleado);
        }

        private async Task<string?> ValidarTraslapePermisoAsync(
            string empleadoId,
            DateTime inicioUtc,
            DateTime finUtc,
            string? excluirId = null)
        {
            var permisosTraslapados = await _repo.GetPermisosActivosEnRangoAsync(empleadoId, inicioUtc, finUtc, excluirId);
            if (permisosTraslapados.Count > 0)
                return "Ya existe otra solicitud de permiso aprobada o pendiente que se traslapa con ese horario.";

            var fechaInicio = HoraCostaRica.FechaLocal(inicioUtc);
            var fechaFin = HoraCostaRica.FechaLocal(finUtc);
            var rangoInicioUtc = HoraCostaRica.InicioDiaUtc(fechaInicio);
            var rangoFinUtc = HoraCostaRica.FinDiaUtcExclusivo(fechaFin).AddTicks(-1);

            var vacacionesTraslapadas = await _repo.GetVacacionesActivasEnRangoAsync(empleadoId, rangoInicioUtc, rangoFinUtc);
            if (vacacionesTraslapadas.Count > 0)
                return "El horario seleccionado se traslapa con una solicitud de vacaciones aprobada o pendiente.";

            return null;
        }

        private async Task<string?> ValidarTraslapeVacacionAsync(
            string empleadoId,
            DateOnly fechaInicio,
            DateOnly fechaFin,
            string? excluirId = null)
        {
            var inicioUtc = HoraCostaRica.InicioDiaUtc(fechaInicio);
            var finUtc = HoraCostaRica.FinDiaUtcExclusivo(fechaFin).AddTicks(-1);

            var vacacionesTraslapadas = await _repo.GetVacacionesActivasEnRangoAsync(empleadoId, inicioUtc, finUtc, excluirId);
            if (vacacionesTraslapadas.Count > 0)
                return "Ya existe otra solicitud de vacaciones aprobada o pendiente en ese rango de fechas.";

            var permisosTraslapados = await _repo.GetPermisosActivosEnRangoAsync(empleadoId, inicioUtc, HoraCostaRica.FinDiaUtcExclusivo(fechaFin));
            if (permisosTraslapados.Count > 0)
                return "El rango de fechas se traslapa con una solicitud de permiso aprobada o pendiente.";

            return null;
        }

        private async Task<HashSet<DateOnly>> ObtenerFeriadosAsync()
        {
            var feriados = await _catalogoService.GetFeriadosAsync();
            return feriados.Select(f => HoraCostaRica.FechaLocal(f.Fecha)).ToHashSet();
        }

        private static int ContarDiasHabilesVacacion(
            EmpleadoResponseDto empleado,
            DateOnly fechaInicio,
            DateOnly fechaFin,
            HashSet<DateOnly> feriados)
        {
            var diasLaborales = (empleado.Horario?.DiasLaborales ?? new List<string>())
                .Select(HoraCostaRica.NormalizarDia)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .ToHashSet();

            var count = 0;
            for (var d = fechaInicio; d <= fechaFin; d = d.AddDays(1))
            {
                if (feriados.Contains(d)) continue;
                var nombreDia = HoraCostaRica.NormalizarDia(HoraCostaRica.NombreDia(d));
                if (diasLaborales.Contains(nombreDia))
                    count++;
            }
            return count;
        }

        private async Task<SaldoVacacionesDto> CalcularSaldoVacacionesInternoAsync(
            EmpleadoResponseDto empleado,
            string? excluirSolicitudId = null)
        {
            var parametros = await _catalogoService.GetParametrosLeyAsync();
            var paramVac = parametros.FirstOrDefault(p =>
                string.Equals(p.Tipo, "Vacaciones", StringComparison.OrdinalIgnoreCase));
            var diasPor50Semanas = paramVac?.Valor > 0 ? paramVac.Valor : 12m;

            var fechaIngresoLocal = HoraCostaRica.FechaLocal(empleado.FechaIngreso);
            var hoyLocal = HoraCostaRica.HoyLocal();
            var diasTranscurridos = Math.Max(0, hoyLocal.DayNumber - fechaIngresoLocal.DayNumber);
            var semanasLaboradas = Math.Round(diasTranscurridos / 7m, 2);
            var acumuladoPorTiempo = Math.Round((semanasLaboradas / 50m) * diasPor50Semanas, 2);

            var movimientos = await _repo.GetMovimientosVacacionesAsync(empleado.Id);
            var acumuladoManual = movimientos
                .Where(m => m.TipoMovimiento == TiposMovimientoVacacion.Acumulado)
                .Sum(m => m.Dias);
            var disfrutados = movimientos
                .Where(m => m.TipoMovimiento == TiposMovimientoVacacion.Disfrutado)
                .Sum(m => m.Dias);

            var pendientes = await _repo.GetVacacionesAsync(
                empleadosIds: new[] { empleado.Id },
                estado: EstadosSolicitud.Pendiente);
            var diasPendientes = pendientes
                .Where(v => v.Id != excluirSolicitudId)
                .Sum(v => v.DiasSolicitados);

            var totalAcumulado = Math.Round(acumuladoPorTiempo + acumuladoManual, 2);
            var saldoDisponible = Math.Max(0m, Math.Round(totalAcumulado - disfrutados - diasPendientes, 2));

            return new SaldoVacacionesDto
            {
                EmpleadoId = empleado.Id,
                EmpleadoNombre = empleado.Nombre,
                FechaIngreso = fechaIngresoLocal,
                SemanasLaboradas = semanasLaboradas,
                DiasPor50Semanas = diasPor50Semanas,
                DiasAcumulados = totalAcumulado,
                DiasDisfrutados = disfrutados,
                DiasEnSolicitudesPendientes = diasPendientes,
                SaldoDisponible = saldoDisponible
            };
        }

        private async Task<ResultadoSolicitud<(decimal HorasValidadas, decimal MontoCalculado)>> ValidarYCalcularHoraExtraAsync(
            UsuarioContexto contexto,
            EmpleadoResponseDto empleado,
            CrearHoraExtraDto dto,
            TipoHoraExtra tipoHoraExtra,
            string? excluirId)
        {
            if (!TimeOnly.TryParse(dto.HoraInicio, out var horaIni) || !TimeOnly.TryParse(dto.HoraFin, out var horaFin))
                return ResultadoSolicitud<(decimal, decimal)>.Falla("El formato de hora inicio/fin debe ser HH:mm.");

            if (horaIni == horaFin)
                return ResultadoSolicitud<(decimal, decimal)>.Falla("La hora de fin debe ser distinta a la hora de inicio.");

            var duracion = horaFin > horaIni
                ? horaFin - horaIni
                : TimeSpan.FromHours(24) - (horaIni - horaFin);
            var horasSolicitadas = Math.Round((decimal)duracion.TotalHours, 2);

            if (horasSolicitadas <= 0 || horasSolicitadas > 16)
                return ResultadoSolicitud<(decimal, decimal)>.Falla("La cantidad de horas extras solicitadas debe estar entre 0.1 y 16 horas.");

            // Validar contra registros de asistencia (RF-HEX-05)
            var asistenciaRes = await _asistenciaService.GetAsistenciaEmpleadoAsync(
                contexto,
                empleado.Id,
                new AsistenciaFiltroDto { FechaInicio = dto.Fecha, FechaFin = dto.Fecha });

            if (!asistenciaRes.Exito || asistenciaRes.Data == null || asistenciaRes.Data.Count == 0)
                return ResultadoSolicitud<(decimal, decimal)>.Falla("No se encontraron marcas de asistencia para la fecha indicada.");

            var registroDia = asistenciaRes.Data.FirstOrDefault(r => r.Fecha == dto.Fecha);
            if (registroDia == null || registroDia.HoraEntrada == null || registroDia.HoraSalida == null || registroDia.HorasTrabajadas <= 0)
                return ResultadoSolicitud<(decimal, decimal)>.Falla("Debe contar con entrada y salida completas en asistencia para solicitar horas extras.");

            var feriados = await ObtenerFeriadosAsync();
            var diasLaborales = (empleado.Horario?.DiasLaborales ?? new List<string>())
                .Select(HoraCostaRica.NormalizarDia)
                .ToHashSet();
            var esDiaLaboral = !feriados.Contains(dto.Fecha) &&
                               diasLaborales.Contains(HoraCostaRica.NormalizarDia(HoraCostaRica.NombreDia(dto.Fecha)));

            var hEntProg = HoraCostaRica.ParseHora(empleado.Horario?.HoraEntrada, new TimeOnly(8, 0));
            var hSalProg = HoraCostaRica.ParseHora(empleado.Horario?.HoraSalida, new TimeOnly(17, 0));
            var durProg = hSalProg > hEntProg
                ? hSalProg - hEntProg
                : TimeSpan.FromHours(24) - (hEntProg - hSalProg);
            var horasJornada = Math.Max(1m, Math.Round((decimal)durProg.TotalHours, 2));

            var extrasEnAsistencia = esDiaLaboral
                ? Math.Max(0m, registroDia.HorasTrabajadas - horasJornada)
                : registroDia.HorasTrabajadas;

            if (extrasEnAsistencia <= 0)
                return ResultadoSolicitud<(decimal, decimal)>.Falla(
                    "Las horas trabajadas en asistencia no superan su jornada ordinaria para esa fecha.");

            // Descontar horas extras ya reclamadas ese mismo día
            var existentesDia = await _repo.GetHorasExtrasActivasEnFechaAsync(
                empleado.Id,
                HoraCostaRica.InicioDiaUtc(dto.Fecha),
                HoraCostaRica.FinDiaUtcExclusivo(dto.Fecha),
                excluirId);
            var yaReclamadas = existentesDia.Sum(x => x.HorasValidadas);
            var disponibles = Math.Max(0m, extrasEnAsistencia - yaReclamadas);

            if (disponibles <= 0)
                return ResultadoSolicitud<(decimal, decimal)>.Falla("Ya se solicitaron todas las horas extras disponibles en asistencia para esta fecha.");

            if (horasSolicitadas > disponibles)
                return ResultadoSolicitud<(decimal, decimal)>.Falla(
                    $"Solo se validan {disponibles:F2} horas extras en asistencia para esa fecha (solicitadas: {horasSolicitadas:F2}).");

            var horasValidadas = Math.Round(horasSolicitadas, 2);
            var horasMes = 30m * horasJornada;
            var valorHora = empleado.SalarioBase / horasMes;
            var montoCalculado = Math.Round(horasValidadas * valorHora * tipoHoraExtra.Recargo, 2);

            return ResultadoSolicitud<(decimal, decimal)>.Ok((horasValidadas, montoCalculado));
        }

        // ==================================================================
        // ALCANCE Y AUTORIZACIÓN POR ROLES
        // ==================================================================

        private static bool EsRrhh(UsuarioContexto contexto) =>
            string.Equals(contexto.Rol, RolRrhh, StringComparison.OrdinalIgnoreCase);

        private static bool EsJefatura(UsuarioContexto contexto) =>
            string.Equals(contexto.Rol, RolJefatura, StringComparison.OrdinalIgnoreCase);

        private async Task<ResultadoSolicitud<List<EmpleadoResponseDto>>> ResolverAlcanceEmpleadosAsync(
            UsuarioContexto contexto,
            string? empleadoIdFiltro,
            string? departamentoIdFiltro,
            bool soloEquipo)
        {
            List<EmpleadoResponseDto> empleados;

            if (EsRrhh(contexto))
            {
                empleados = soloEquipo && !string.IsNullOrWhiteSpace(contexto.EmpleadoId)
                    ? await _empleadoService.GetByJefaturaAsync(contexto.EmpleadoId)
                    : await _empleadoService.GetAllAsync();
            }
            else if (EsJefatura(contexto))
            {
                if (string.IsNullOrWhiteSpace(contexto.EmpleadoId))
                    return ResultadoSolicitud<List<EmpleadoResponseDto>>.Falla("El usuario de jefatura no tiene un empleado asociado.");

                var subordinados = await _empleadoService.GetByJefaturaAsync(contexto.EmpleadoId);
                if (soloEquipo)
                {
                    empleados = subordinados;
                }
                else
                {
                    var propio = await _empleadoService.GetByIdAsync(contexto.EmpleadoId);
                    empleados = subordinados;
                    if (propio != null && empleados.All(e => e.Id != propio.Id))
                        empleados.Insert(0, propio);
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(contexto.EmpleadoId))
                    return ResultadoSolicitud<List<EmpleadoResponseDto>>.Falla("El usuario autenticado no tiene un empleado asociado.");

                var propio = await _empleadoService.GetByIdAsync(contexto.EmpleadoId);
                empleados = propio == null ? new List<EmpleadoResponseDto>() : new List<EmpleadoResponseDto> { propio };
            }

            if (!string.IsNullOrWhiteSpace(empleadoIdFiltro))
            {
                if (!ObjectId.TryParse(empleadoIdFiltro, out _))
                    return ResultadoSolicitud<List<EmpleadoResponseDto>>.Falla("Identificador de empleado inválido.");

                var match = empleados.FirstOrDefault(e => e.Id == empleadoIdFiltro);
                if (match == null)
                    return ResultadoSolicitud<List<EmpleadoResponseDto>>.Prohibicion("No tiene permiso para consultar solicitudes de ese empleado.");

                empleados = new List<EmpleadoResponseDto> { match };
            }

            if (!string.IsNullOrWhiteSpace(departamentoIdFiltro))
            {
                if (!ObjectId.TryParse(departamentoIdFiltro, out _))
                    return ResultadoSolicitud<List<EmpleadoResponseDto>>.Falla("Identificador de departamento inválido.");

                empleados = empleados.Where(e => e.DepartamentoId == departamentoIdFiltro).ToList();
            }

            return ResultadoSolicitud<List<EmpleadoResponseDto>>.Ok(empleados);
        }

        private async Task<ResultadoSolicitud<bool>> PuedeVerEmpleadoAsync(UsuarioContexto contexto, string empleadoId)
        {
            if (EsRrhh(contexto)) return ResultadoSolicitud<bool>.Ok(true);
            if (contexto.EmpleadoId == empleadoId) return ResultadoSolicitud<bool>.Ok(true);

            if (EsJefatura(contexto) && !string.IsNullOrWhiteSpace(contexto.EmpleadoId))
            {
                var subordinados = await _empleadoService.GetByJefaturaAsync(contexto.EmpleadoId);
                if (subordinados.Any(e => e.Id == empleadoId))
                    return ResultadoSolicitud<bool>.Ok(true);
            }

            return ResultadoSolicitud<bool>.Prohibicion("No tiene permiso para acceder a solicitudes de ese colaborador.");
        }

        private async Task<ResultadoSolicitud<bool>> PuedeResolverSolicitudAsync(UsuarioContexto contexto, string empleadoSolicitanteId)
        {
            if (EsRrhh(contexto))
                return ResultadoSolicitud<bool>.Ok(true);

            if (EsJefatura(contexto) && !string.IsNullOrWhiteSpace(contexto.EmpleadoId))
            {
                if (contexto.EmpleadoId == empleadoSolicitanteId)
                    return ResultadoSolicitud<bool>.Prohibicion("No puede aprobar ni rechazar su propia solicitud.");

                var subordinados = await _empleadoService.GetByJefaturaAsync(contexto.EmpleadoId);
                if (subordinados.Any(e => e.Id == empleadoSolicitanteId))
                    return ResultadoSolicitud<bool>.Ok(true);
            }

            return ResultadoSolicitud<bool>.Prohibicion("No tiene permisos de jefatura o RR.HH. para resolver esta solicitud.");
        }

        private static HistorialEstadoSolicitud CrearHistorial(
            string? estadoAnterior,
            string estadoNuevo,
            UsuarioContexto contexto,
            string nombreFallback,
            string? observacion)
        {
            var usuarioId = ObjectId.TryParse(contexto.UsuarioId, out _)
                ? contexto.UsuarioId
                : ObjectId.Empty.ToString();

            return new HistorialEstadoSolicitud
            {
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                UsuarioId = usuarioId,
                UsuarioNombre = string.IsNullOrWhiteSpace(contexto.Nombre) ? nombreFallback : contexto.Nombre!,
                Observacion = observacion,
                Fecha = HoraCostaRica.AhoraUtc()
            };
        }

        // ==================================================================
        // MAPEOS A DTOs
        // ==================================================================

        private async Task<PermisoResponseDto> MapPermisoAsync(SolicitudPermiso entidad) =>
            (await MapPermisosAsync(new List<SolicitudPermiso> { entidad })).First();

        private async Task<List<PermisoResponseDto>> MapPermisosAsync(List<SolicitudPermiso> lista)
        {
            if (lista.Count == 0) return new List<PermisoResponseDto>();

            var empleados = (await _empleadoService.GetAllAsync()).ToDictionary(e => e.Id);
            var tipos = (await _catalogoService.GetTiposPermisoAsync()).ToDictionary(t => t.Id!);

            return lista.Select(p =>
            {
                empleados.TryGetValue(p.EmpleadoId, out var emp);
                tipos.TryGetValue(p.TipoPermisoId, out var tipo);
                EmpleadoResponseDto? aprobador = null;
                if (!string.IsNullOrWhiteSpace(p.AprobadorId))
                    empleados.TryGetValue(p.AprobadorId, out aprobador);

                return new PermisoResponseDto
                {
                    Id = p.Id ?? string.Empty,
                    EmpleadoId = p.EmpleadoId,
                    EmpleadoNombre = emp?.Nombre ?? "Empleado",
                    EmpleadoIdentificacion = emp?.Identificacion ?? string.Empty,
                    DepartamentoId = emp?.DepartamentoId ?? string.Empty,
                    DepartamentoNombre = emp?.DepartamentoNombre ?? string.Empty,
                    EmpleadoFotoBase64 = emp?.FotoBase64,
                    TipoPermisoId = p.TipoPermisoId,
                    TipoPermisoNombre = tipo?.Nombre ?? "Tipo de permiso",
                    FechaHoraInicio = p.FechaHoraInicio,
                    FechaHoraFin = p.FechaHoraFin,
                    HorasSolicitadas = Math.Round((p.FechaHoraFin - p.FechaHoraInicio).TotalHours, 2),
                    Motivo = p.Motivo,
                    ConGoceSalario = p.ConGoceSalario,
                    Estado = p.Estado,
                    AprobadorId = p.AprobadorId,
                    AprobadorNombre = aprobador?.Nombre ?? p.HistorialEstados.LastOrDefault(h => h.EstadoNuevo == p.Estado)?.UsuarioNombre,
                    Observacion = p.Observacion,
                    FechaCreacion = p.FechaCreacion,
                    FechaResolucion = p.FechaResolucion,
                    HistorialEstados = MapHistorial(p.HistorialEstados)
                };
            }).ToList();
        }

        private async Task<VacacionResponseDto> MapVacacionAsync(SolicitudVacacion entidad) =>
            (await MapVacacionesAsync(new List<SolicitudVacacion> { entidad })).First();

        private async Task<List<VacacionResponseDto>> MapVacacionesAsync(List<SolicitudVacacion> lista)
        {
            if (lista.Count == 0) return new List<VacacionResponseDto>();

            var empleados = (await _empleadoService.GetAllAsync()).ToDictionary(e => e.Id);

            return lista.Select(v =>
            {
                empleados.TryGetValue(v.EmpleadoId, out var emp);
                EmpleadoResponseDto? aprobador = null;
                if (!string.IsNullOrWhiteSpace(v.AprobadorId))
                    empleados.TryGetValue(v.AprobadorId, out aprobador);

                return new VacacionResponseDto
                {
                    Id = v.Id ?? string.Empty,
                    EmpleadoId = v.EmpleadoId,
                    EmpleadoNombre = emp?.Nombre ?? "Empleado",
                    EmpleadoIdentificacion = emp?.Identificacion ?? string.Empty,
                    DepartamentoId = emp?.DepartamentoId ?? string.Empty,
                    DepartamentoNombre = emp?.DepartamentoNombre ?? string.Empty,
                    EmpleadoFotoBase64 = emp?.FotoBase64,
                    FechaInicio = HoraCostaRica.FechaLocal(v.FechaInicio),
                    FechaFin = HoraCostaRica.FechaLocal(v.FechaFin),
                    DiasSolicitados = v.DiasSolicitados,
                    Estado = v.Estado,
                    AprobadorId = v.AprobadorId,
                    AprobadorNombre = aprobador?.Nombre ?? v.HistorialEstados.LastOrDefault(h => h.EstadoNuevo == v.Estado)?.UsuarioNombre,
                    Observacion = v.Observacion,
                    FechaCreacion = v.FechaCreacion,
                    FechaResolucion = v.FechaResolucion,
                    HistorialEstados = MapHistorial(v.HistorialEstados)
                };
            }).ToList();
        }

        private async Task<HoraExtraResponseDto> MapHoraExtraAsync(SolicitudHoraExtra entidad) =>
            (await MapHorasExtrasAsync(new List<SolicitudHoraExtra> { entidad })).First();

        private async Task<List<HoraExtraResponseDto>> MapHorasExtrasAsync(List<SolicitudHoraExtra> lista)
        {
            if (lista.Count == 0) return new List<HoraExtraResponseDto>();

            var empleados = (await _empleadoService.GetAllAsync()).ToDictionary(e => e.Id);
            var tipos = (await _catalogoService.GetTiposHoraExtraAsync()).ToDictionary(t => t.Id!);

            return lista.Select(h =>
            {
                empleados.TryGetValue(h.EmpleadoId, out var emp);
                tipos.TryGetValue(h.TipoHoraExtraId, out var tipo);
                EmpleadoResponseDto? aprobador = null;
                if (!string.IsNullOrWhiteSpace(h.AprobadorId))
                    empleados.TryGetValue(h.AprobadorId, out aprobador);

                return new HoraExtraResponseDto
                {
                    Id = h.Id ?? string.Empty,
                    EmpleadoId = h.EmpleadoId,
                    EmpleadoNombre = emp?.Nombre ?? "Empleado",
                    EmpleadoIdentificacion = emp?.Identificacion ?? string.Empty,
                    DepartamentoId = emp?.DepartamentoId ?? string.Empty,
                    DepartamentoNombre = emp?.DepartamentoNombre ?? string.Empty,
                    EmpleadoFotoBase64 = emp?.FotoBase64,
                    Fecha = HoraCostaRica.FechaLocal(h.Fecha),
                    HoraInicio = h.HoraInicio,
                    HoraFin = h.HoraFin,
                    TipoHoraExtraId = h.TipoHoraExtraId,
                    TipoHoraExtraNombre = tipo?.Nombre ?? "Tipo",
                    Recargo = tipo?.Recargo ?? 1.5m,
                    Justificacion = h.Justificacion,
                    Estado = h.Estado,
                    AprobadorId = h.AprobadorId,
                    AprobadorNombre = aprobador?.Nombre ?? h.HistorialEstados.LastOrDefault(x => x.EstadoNuevo == h.Estado)?.UsuarioNombre,
                    Observacion = h.Observacion,
                    HorasValidadas = h.HorasValidadas,
                    MontoCalculado = h.MontoCalculado,
                    FechaCreacion = h.FechaCreacion,
                    FechaResolucion = h.FechaResolucion,
                    HistorialEstados = MapHistorial(h.HistorialEstados)
                };
            }).ToList();
        }

        private static List<HistorialEstadoDto> MapHistorial(List<HistorialEstadoSolicitud> historial) =>
            historial.Select(h => new HistorialEstadoDto
            {
                EstadoAnterior = h.EstadoAnterior,
                EstadoNuevo = h.EstadoNuevo,
                UsuarioId = h.UsuarioId,
                UsuarioNombre = h.UsuarioNombre,
                Observacion = h.Observacion,
                Fecha = h.Fecha
            }).ToList();
    }
}
