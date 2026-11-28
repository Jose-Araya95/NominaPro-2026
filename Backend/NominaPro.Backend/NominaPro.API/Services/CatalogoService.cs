using NominaPro.API.DTOs.Catalogos;
using NominaPro.API.Entities;
using NominaPro.API.Repositories.Interfaces;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Services
{
    public class CatalogoService : ICatalogoService
    {
        private readonly IBaseRepository<Departamento> _deptos;
        private readonly IBaseRepository<TipoPermiso> _tiposPermiso;
        private readonly IBaseRepository<TipoHoraExtra> _tiposHoraExtra;
        private readonly IBaseRepository<MotivoLiquidacion> _motivosLiq;
        private readonly IBaseRepository<Feriado> _feriados;
        private readonly IBaseRepository<ParametroLey> _parametrosLey;

        public CatalogoService(
            IBaseRepository<Departamento> deptos,
            IBaseRepository<TipoPermiso> tiposPermiso,
            IBaseRepository<TipoHoraExtra> tiposHoraExtra,
            IBaseRepository<MotivoLiquidacion> motivosLiq,
            IBaseRepository<Feriado> feriados,
            IBaseRepository<ParametroLey> parametrosLey)
        {
            _deptos = deptos;
            _tiposPermiso = tiposPermiso;
            _tiposHoraExtra = tiposHoraExtra;
            _motivosLiq = motivosLiq;
            _feriados = feriados;
            _parametrosLey = parametrosLey;
        }

        // Departamentos
        public Task<List<Departamento>> GetDepartamentosAsync() => _deptos.GetAllAsync();
        public async Task<Departamento> CreateDepartamentoAsync(DepartamentoDto dto)
        {
            var entity = new Departamento { Nombre = dto.Nombre, Descripcion = dto.Descripcion };
            await _deptos.CreateAsync(entity);
            return entity;
        }
        public Task<bool> UpdateDepartamentoAsync(string id, DepartamentoDto dto) =>
            _deptos.UpdateAsync(id, new Departamento { Id = id, Nombre = dto.Nombre, Descripcion = dto.Descripcion });

        // Tipos de Permiso
        public Task<List<TipoPermiso>> GetTiposPermisoAsync() => _tiposPermiso.GetAllAsync();
        public async Task<TipoPermiso> CreateTipoPermisoAsync(TipoPermisoDto dto)
        {
            var entity = new TipoPermiso { Nombre = dto.Nombre, Descripcion = dto.Descripcion };
            await _tiposPermiso.CreateAsync(entity);
            return entity;
        }
        public Task<bool> UpdateTipoPermisoAsync(string id, TipoPermisoDto dto) =>
            _tiposPermiso.UpdateAsync(id, new TipoPermiso { Id = id, Nombre = dto.Nombre, Descripcion = dto.Descripcion });

        // Tipos de Hora Extra
        public Task<List<TipoHoraExtra>> GetTiposHoraExtraAsync() => _tiposHoraExtra.GetAllAsync();
        public async Task<TipoHoraExtra> CreateTipoHoraExtraAsync(TipoHoraExtraDto dto)
        {
            var entity = new TipoHoraExtra { Nombre = dto.Nombre, Recargo = dto.Recargo };
            await _tiposHoraExtra.CreateAsync(entity);
            return entity;
        }
        public Task<bool> UpdateTipoHoraExtraAsync(string id, TipoHoraExtraDto dto) =>
            _tiposHoraExtra.UpdateAsync(id, new TipoHoraExtra { Id = id, Nombre = dto.Nombre, Recargo = dto.Recargo });

        // Motivos de Liquidación
        public Task<List<MotivoLiquidacion>> GetMotivosLiquidacionAsync() => _motivosLiq.GetAllAsync();
        public async Task<MotivoLiquidacion> CreateMotivoLiquidacionAsync(MotivoLiquidacionDto dto)
        {
            var entity = new MotivoLiquidacion { Nombre = dto.Nombre, Descripcion = dto.Descripcion };
            await _motivosLiq.CreateAsync(entity);
            return entity;
        }
        public Task<bool> UpdateMotivoLiquidacionAsync(string id, MotivoLiquidacionDto dto) =>
            _motivosLiq.UpdateAsync(id, new MotivoLiquidacion { Id = id, Nombre = dto.Nombre, Descripcion = dto.Descripcion });

        // Feriados
        public Task<List<Feriado>> GetFeriadosAsync() => _feriados.GetAllAsync();
        public async Task<Feriado> CreateFeriadoAsync(FeriadoDto dto)
        {
            var entity = new Feriado { Nombre = dto.Nombre, Fecha = DateTime.SpecifyKind(dto.Fecha.Date, DateTimeKind.Utc) };
            await _feriados.CreateAsync(entity);
            return entity;
        }
        public Task<bool> UpdateFeriadoAsync(string id, FeriadoDto dto) =>
            _feriados.UpdateAsync(id, new Feriado { Id = id, Nombre = dto.Nombre, Fecha = DateTime.SpecifyKind(dto.Fecha.Date, DateTimeKind.Utc) });

        // Parámetros de Ley
        public Task<List<ParametroLey>> GetParametrosLeyAsync() => _parametrosLey.GetAllAsync();
        public async Task<ParametroLey> CreateParametroLeyAsync(ParametroLeyDto dto)
        {
            var entity = new ParametroLey
            {
                Tipo = dto.Tipo,
                Nombre = dto.Nombre,
                Valor = dto.Valor,
                LimiteInferior = dto.LimiteInferior,
                LimiteSuperior = dto.LimiteSuperior
            };
            await _parametrosLey.CreateAsync(entity);
            return entity;
        }
        public Task<bool> UpdateParametroLeyAsync(string id, ParametroLeyDto dto) =>
            _parametrosLey.UpdateAsync(id, new ParametroLey
            {
                Id = id,
                Tipo = dto.Tipo,
                Nombre = dto.Nombre,
                Valor = dto.Valor,
                LimiteInferior = dto.LimiteInferior,
                LimiteSuperior = dto.LimiteSuperior
            });
    }
}