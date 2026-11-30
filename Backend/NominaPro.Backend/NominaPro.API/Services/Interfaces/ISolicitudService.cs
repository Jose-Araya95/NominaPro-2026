using NominaPro.API.DTOs.Solicitudes;

namespace NominaPro.API.Services.Interfaces
{
    public class ResultadoSolicitud<T>
    {
        public bool Exito { get; init; }
        public T? Data { get; init; }
        public string? Error { get; init; }
        public bool Prohibido { get; init; }
        public bool NoEncontrado { get; init; }

        public static ResultadoSolicitud<T> Ok(T data) => new() { Exito = true, Data = data };
        public static ResultadoSolicitud<T> Falla(string error) => new() { Error = error };
        public static ResultadoSolicitud<T> Prohibicion(string error) => new() { Prohibido = true, Error = error };
        public static ResultadoSolicitud<T> Ausente(string error) => new() { NoEncontrado = true, Error = error };
    }

    public interface ISolicitudService
    {
        // Permisos
        Task<ResultadoSolicitud<PermisoResponseDto>> CrearPermisoAsync(UsuarioContexto contexto, CrearPermisoDto dto);
        Task<ResultadoSolicitud<List<PermisoResponseDto>>> GetPermisosAsync(UsuarioContexto contexto, PermisoFiltroDto filtro);
        Task<ResultadoSolicitud<PermisoResponseDto>> GetPermisoByIdAsync(UsuarioContexto contexto, string id);
        Task<ResultadoSolicitud<PermisoResponseDto>> ActualizarPermisoAsync(UsuarioContexto contexto, string id, ActualizarPermisoDto dto);
        Task<ResultadoSolicitud<PermisoResponseDto>> CancelarPermisoAsync(UsuarioContexto contexto, string id);
        Task<ResultadoSolicitud<PermisoResponseDto>> AprobarPermisoAsync(UsuarioContexto contexto, string id, ResolucionSolicitudDto? dto);
        Task<ResultadoSolicitud<PermisoResponseDto>> RechazarPermisoAsync(UsuarioContexto contexto, string id, ResolucionSolicitudDto dto);

        // Vacaciones
        Task<ResultadoSolicitud<VacacionResponseDto>> CrearVacacionAsync(UsuarioContexto contexto, CrearVacacionDto dto);
        Task<ResultadoSolicitud<List<VacacionResponseDto>>> GetVacacionesAsync(UsuarioContexto contexto, VacacionFiltroDto filtro);
        Task<ResultadoSolicitud<VacacionResponseDto>> GetVacacionByIdAsync(UsuarioContexto contexto, string id);
        Task<ResultadoSolicitud<VacacionResponseDto>> ActualizarVacacionAsync(UsuarioContexto contexto, string id, ActualizarVacacionDto dto);
        Task<ResultadoSolicitud<VacacionResponseDto>> CancelarVacacionAsync(UsuarioContexto contexto, string id);
        Task<ResultadoSolicitud<VacacionResponseDto>> AprobarVacacionAsync(UsuarioContexto contexto, string id, ResolucionSolicitudDto? dto);
        Task<ResultadoSolicitud<VacacionResponseDto>> RechazarVacacionAsync(UsuarioContexto contexto, string id, ResolucionSolicitudDto dto);
        Task<ResultadoSolicitud<SaldoVacacionesDto>> GetSaldoVacacionesAsync(UsuarioContexto contexto, string empleadoId);
        Task<ResultadoSolicitud<List<MovimientoVacacionDto>>> GetMovimientosVacacionesAsync(UsuarioContexto contexto, string empleadoId);

        // Horas Extras
        Task<ResultadoSolicitud<HoraExtraResponseDto>> CrearHoraExtraAsync(UsuarioContexto contexto, CrearHoraExtraDto dto);
        Task<ResultadoSolicitud<List<HoraExtraResponseDto>>> GetHorasExtrasAsync(UsuarioContexto contexto, HoraExtraFiltroDto filtro);
        Task<ResultadoSolicitud<HoraExtraResponseDto>> GetHoraExtraByIdAsync(UsuarioContexto contexto, string id);
        Task<ResultadoSolicitud<HoraExtraResponseDto>> ActualizarHoraExtraAsync(UsuarioContexto contexto, string id, ActualizarHoraExtraDto dto);
        Task<ResultadoSolicitud<HoraExtraResponseDto>> CancelarHoraExtraAsync(UsuarioContexto contexto, string id);
        Task<ResultadoSolicitud<HoraExtraResponseDto>> AprobarHoraExtraAsync(UsuarioContexto contexto, string id, ResolucionSolicitudDto? dto);
        Task<ResultadoSolicitud<HoraExtraResponseDto>> RechazarHoraExtraAsync(UsuarioContexto contexto, string id, ResolucionSolicitudDto dto);
        Task<ResultadoSolicitud<ReporteHorasExtrasDto>> GetReporteHorasExtrasAsync(UsuarioContexto contexto, HoraExtraFiltroDto filtro);
    }
}
