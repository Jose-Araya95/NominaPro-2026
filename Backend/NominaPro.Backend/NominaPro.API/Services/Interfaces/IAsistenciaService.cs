using NominaPro.API.DTOs.Asistencia;

namespace NominaPro.API.Services.Interfaces
{
    public interface IAsistenciaService
    {
        Task<ResultadoAsistencia<MarcaAsistenciaDto>> RegistrarEntradaAsync(UsuarioContexto contexto);

        Task<ResultadoAsistencia<MarcaAsistenciaDto>> RegistrarSalidaAsync(UsuarioContexto contexto);

        Task<ResultadoAsistencia<List<MarcaAsistenciaDto>>> GetMisMarcasAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro);

        Task<ResultadoAsistencia<List<RegistroAsistenciaDto>>> GetAsistenciaGeneralAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro);

        Task<ResultadoAsistencia<MarcaAsistenciaDto>> GetMarcaPorIdAsync(
            UsuarioContexto contexto,
            string id);

        Task<ResultadoAsistencia<List<RegistroAsistenciaDto>>> GetAsistenciaEmpleadoAsync(
            UsuarioContexto contexto,
            string empleadoId,
            AsistenciaFiltroDto filtro);

        Task<ResultadoAsistencia<ResumenMensualDto>> GetResumenMensualAsync(
            UsuarioContexto contexto,
            AsistenciaFiltroDto filtro);

        Task<ResultadoAsistencia<bool>> AjustarMarcaAsync(
            UsuarioContexto contexto,
            string marcaId,
            AjustarMarcaDto dto);

        Task<ResultadoAsistencia<List<AjusteAsistenciaDto>>> GetAjustesAsync(
            UsuarioContexto contexto,
            AjusteFiltroDto filtro);
    }
}
