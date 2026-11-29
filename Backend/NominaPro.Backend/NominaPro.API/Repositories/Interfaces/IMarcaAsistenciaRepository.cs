using NominaPro.API.Entities;

namespace NominaPro.API.Repositories.Interfaces
{
    public interface IMarcaAsistenciaRepository
    {
        Task<MarcaAsistencia?> GetByIdAsync(string id);
        Task<List<MarcaAsistencia>> GetByIdsAsync(IEnumerable<string> ids);
        Task<MarcaAsistencia?> GetUltimaMarcaAsync(string empleadoId);
        Task<List<MarcaAsistencia>> GetByEmpleadoAsync(
            string empleadoId,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo);
        Task<List<MarcaAsistencia>> GetByEmpleadosAsync(
            IReadOnlyCollection<string> empleadosIds,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo);
        Task<List<MarcaAsistencia>> GetAllAsync(
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo,
            string? empleadoId = null);

        Task CreateAsync(MarcaAsistencia marca);
        Task<bool> UpdateFechaHoraAsync(string id, DateTime fechaHoraUtc);

        Task CreateAjusteAsync(AjusteAsistencia ajuste);
        Task<List<AjusteAsistencia>> GetAjustesAsync(
            string? empleadoId,
            string? marcaId,
            DateTime? desdeUtc,
            DateTime? hastaUtcExclusivo);
    }
}
