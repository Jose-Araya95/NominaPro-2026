using NominaPro.API.DTOs.Solicitudes;

namespace NominaPro.API.Services.Interfaces
{
    public interface ISolicitudConsultaService
    {
        Task<List<DiaJustificadoDto>> ObtenerPermisosYVacacionesAprobadasAsync(
            IEnumerable<string> empleadosIds,
            DateOnly desde,
            DateOnly hasta);
    }
}
