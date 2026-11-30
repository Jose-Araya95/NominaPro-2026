using NominaPro.API.Entities;

namespace NominaPro.API.Repositories.Interfaces
{
    public interface ISolicitudRepository
    {
        // Permisos
        Task<SolicitudPermiso?> GetPermisoByIdAsync(string id);
        Task<List<SolicitudPermiso>> GetPermisosAsync(
            IEnumerable<string>? empleadosIds = null,
            DateTime? desdeUtc = null,
            DateTime? hastaUtcExclusivo = null,
            string? estado = null,
            string? tipoPermisoId = null);
        Task<List<SolicitudPermiso>> GetPermisosActivosEnRangoAsync(
            string empleadoId,
            DateTime inicioUtc,
            DateTime finUtc,
            string? excluirId = null);
        Task<SolicitudPermiso> CreatePermisoAsync(SolicitudPermiso permiso);
        Task UpdatePermisoAsync(SolicitudPermiso permiso);

        // Vacaciones
        Task<SolicitudVacacion?> GetVacacionByIdAsync(string id);
        Task<List<SolicitudVacacion>> GetVacacionesAsync(
            IEnumerable<string>? empleadosIds = null,
            DateTime? desdeUtc = null,
            DateTime? hastaUtcExclusivo = null,
            string? estado = null);
        Task<List<SolicitudVacacion>> GetVacacionesActivasEnRangoAsync(
            string empleadoId,
            DateTime inicioUtc,
            DateTime finUtc,
            string? excluirId = null);
        Task<SolicitudVacacion> CreateVacacionAsync(SolicitudVacacion vacacion);
        Task UpdateVacacionAsync(SolicitudVacacion vacacion);

        // Movimientos de vacaciones
        Task<List<MovimientoVacacion>> GetMovimientosVacacionesAsync(string empleadoId);
        Task<MovimientoVacacion> CreateMovimientoVacacionAsync(MovimientoVacacion movimiento);

        // Horas extras
        Task<SolicitudHoraExtra?> GetHoraExtraByIdAsync(string id);
        Task<List<SolicitudHoraExtra>> GetHorasExtrasAsync(
            IEnumerable<string>? empleadosIds = null,
            DateTime? desdeUtc = null,
            DateTime? hastaUtcExclusivo = null,
            string? estado = null,
            string? tipoHoraExtraId = null);
        Task<List<SolicitudHoraExtra>> GetHorasExtrasActivasEnFechaAsync(
            string empleadoId,
            DateTime fechaInicioUtc,
            DateTime fechaFinUtcExclusivo,
            string? excluirId = null);
        Task<SolicitudHoraExtra> CreateHoraExtraAsync(SolicitudHoraExtra horaExtra);
        Task UpdateHoraExtraAsync(SolicitudHoraExtra horaExtra);
    }
}
