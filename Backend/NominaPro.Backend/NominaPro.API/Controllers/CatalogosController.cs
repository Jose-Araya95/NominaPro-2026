using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaPro.API.DTOs.Catalogos;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api")]
    [Authorize]
    public class CatalogosController : ControllerBase
    {
        private readonly ICatalogoService _catalogoService;

        public CatalogosController(ICatalogoService catalogoService)
        {
            _catalogoService = catalogoService;
        }

        // --- DEPARTAMENTOS ---
        [HttpGet("departamentos")]
        public async Task<IActionResult> GetDepartamentos() => Ok(await _catalogoService.GetDepartamentosAsync());

        [HttpPost("departamentos")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> CreateDepartamento([FromBody] DepartamentoDto dto) =>
            Ok(await _catalogoService.CreateDepartamentoAsync(dto));

        [HttpPut("departamentos/{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> UpdateDepartamento(string id, [FromBody] DepartamentoDto dto) =>
            await _catalogoService.UpdateDepartamentoAsync(id, dto) ? NoContent() : NotFound();

        // --- TIPOS DE PERMISO ---
        [HttpGet("tipos-permiso")]
        public async Task<IActionResult> GetTiposPermiso() => Ok(await _catalogoService.GetTiposPermisoAsync());

        [HttpPost("tipos-permiso")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> CreateTipoPermiso([FromBody] TipoPermisoDto dto) =>
            Ok(await _catalogoService.CreateTipoPermisoAsync(dto));

        [HttpPut("tipos-permiso/{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> UpdateTipoPermiso(string id, [FromBody] TipoPermisoDto dto) =>
            await _catalogoService.UpdateTipoPermisoAsync(id, dto) ? NoContent() : NotFound();

        // --- TIPOS DE HORA EXTRA ---
        [HttpGet("tipos-hora-extra")]
        public async Task<IActionResult> GetTiposHoraExtra() => Ok(await _catalogoService.GetTiposHoraExtraAsync());

        [HttpPost("tipos-hora-extra")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> CreateTipoHoraExtra([FromBody] TipoHoraExtraDto dto) =>
            Ok(await _catalogoService.CreateTipoHoraExtraAsync(dto));

        [HttpPut("tipos-hora-extra/{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> UpdateTipoHoraExtra(string id, [FromBody] TipoHoraExtraDto dto) =>
            await _catalogoService.UpdateTipoHoraExtraAsync(id, dto) ? NoContent() : NotFound();

        // --- MOTIVOS DE LIQUIDACIÓN ---
        [HttpGet("motivos-liquidacion")]
        public async Task<IActionResult> GetMotivosLiquidacion() => Ok(await _catalogoService.GetMotivosLiquidacionAsync());

        [HttpPost("motivos-liquidacion")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> CreateMotivoLiquidacion([FromBody] MotivoLiquidacionDto dto) =>
            Ok(await _catalogoService.CreateMotivoLiquidacionAsync(dto));

        [HttpPut("motivos-liquidacion/{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> UpdateMotivoLiquidacion(string id, [FromBody] MotivoLiquidacionDto dto) =>
            await _catalogoService.UpdateMotivoLiquidacionAsync(id, dto) ? NoContent() : NotFound();

        // --- FERIADOS ---
        [HttpGet("feriados")]
        public async Task<IActionResult> GetFeriados() => Ok(await _catalogoService.GetFeriadosAsync());

        [HttpPost("feriados")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> CreateFeriado([FromBody] FeriadoDto dto) =>
            Ok(await _catalogoService.CreateFeriadoAsync(dto));

        [HttpPut("feriados/{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> UpdateFeriado(string id, [FromBody] FeriadoDto dto) =>
            await _catalogoService.UpdateFeriadoAsync(id, dto) ? NoContent() : NotFound();

        // --- PARÁMETROS DE LEY ---
        [HttpGet("parametros-ley")]
        public async Task<IActionResult> GetParametrosLey() => Ok(await _catalogoService.GetParametrosLeyAsync());

        [HttpPost("parametros-ley")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> CreateParametroLey([FromBody] ParametroLeyDto dto) =>
            Ok(await _catalogoService.CreateParametroLeyAsync(dto));

        [HttpPut("parametros-ley/{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> UpdateParametroLey(string id, [FromBody] ParametroLeyDto dto) =>
            await _catalogoService.UpdateParametroLeyAsync(id, dto) ? NoContent() : NotFound();
    }
}