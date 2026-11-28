using NominaPro.API.DTOs.Catalogos;
using NominaPro.API.Entities;

namespace NominaPro.API.Services.Interfaces
{
    public interface ICatalogoService
    {
        // Departamentos
        Task<List<Departamento>> GetDepartamentosAsync();
        Task<Departamento> CreateDepartamentoAsync(DepartamentoDto dto);
        Task<bool> UpdateDepartamentoAsync(string id, DepartamentoDto dto);

        // Tipos de Permiso
        Task<List<TipoPermiso>> GetTiposPermisoAsync();
        Task<TipoPermiso> CreateTipoPermisoAsync(TipoPermisoDto dto);
        Task<bool> UpdateTipoPermisoAsync(string id, TipoPermisoDto dto);

        // Tipos de Hora Extra
        Task<List<TipoHoraExtra>> GetTiposHoraExtraAsync();
        Task<TipoHoraExtra> CreateTipoHoraExtraAsync(TipoHoraExtraDto dto);
        Task<bool> UpdateTipoHoraExtraAsync(string id, TipoHoraExtraDto dto);

        // Motivos de Liquidación
        Task<List<MotivoLiquidacion>> GetMotivosLiquidacionAsync();
        Task<MotivoLiquidacion> CreateMotivoLiquidacionAsync(MotivoLiquidacionDto dto);
        Task<bool> UpdateMotivoLiquidacionAsync(string id, MotivoLiquidacionDto dto);

        // Feriados
        Task<List<Feriado>> GetFeriadosAsync();
        Task<Feriado> CreateFeriadoAsync(FeriadoDto dto);
        Task<bool> UpdateFeriadoAsync(string id, FeriadoDto dto);

        // Parámetros de Ley
        Task<List<ParametroLey>> GetParametrosLeyAsync();
        Task<ParametroLey> CreateParametroLeyAsync(ParametroLeyDto dto);
        Task<bool> UpdateParametroLeyAsync(string id, ParametroLeyDto dto);
    }
}