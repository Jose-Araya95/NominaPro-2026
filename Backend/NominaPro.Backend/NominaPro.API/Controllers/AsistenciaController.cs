using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaPro.API.DTOs.Asistencia;
using NominaPro.API.Services;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AsistenciaController : ControllerBase
    {
        private readonly IAsistenciaService _asistenciaService;

        public AsistenciaController(IAsistenciaService asistenciaService)
        {
            _asistenciaService = asistenciaService;
        }

        private UsuarioContexto Contexto => new(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            User.FindFirst("empleadoId")?.Value,
            User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            User.FindFirst("nombre")?.Value);

        [HttpPost("entrada")]
        public async Task<IActionResult> RegistrarEntrada() =>
            Responder(await _asistenciaService.RegistrarEntradaAsync(Contexto));

        [HttpPost("salida")]
        public async Task<IActionResult> RegistrarSalida() =>
            Responder(await _asistenciaService.RegistrarSalidaAsync(Contexto));

        [HttpGet("mis-marcas")]
        public async Task<IActionResult> MisMarcas([FromQuery] AsistenciaFiltroDto filtro) =>
            Responder(await _asistenciaService.GetMisMarcasAsync(Contexto, filtro));

        [HttpGet]
        public async Task<IActionResult> General([FromQuery] AsistenciaFiltroDto filtro) =>
            Responder(await _asistenciaService.GetAsistenciaGeneralAsync(Contexto, filtro));

        [HttpGet("resumen-mensual")]
        public async Task<IActionResult> ResumenMensual([FromQuery] AsistenciaFiltroDto filtro) =>
            Responder(await _asistenciaService.GetResumenMensualAsync(Contexto, filtro));

        [HttpGet("empleado/{empleadoId:length(24)}")]
        public async Task<IActionResult> AsistenciaEmpleado(
            string empleadoId,
            [FromQuery] AsistenciaFiltroDto filtro) =>
            Responder(await _asistenciaService.GetAsistenciaEmpleadoAsync(Contexto, empleadoId, filtro));

        [HttpGet("{id:length(24)}")]
        public async Task<IActionResult> GetById(string id) =>
            Responder(await _asistenciaService.GetMarcaPorIdAsync(Contexto, id));

        [HttpPut("{id:length(24)}/ajustar")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> Ajustar(string id, [FromBody] AjustarMarcaDto dto)
        {
            var resultado = await _asistenciaService.AjustarMarcaAsync(Contexto, id, dto);
            if (!resultado.Exito) return Responder(resultado);

            return Ok(new { mensaje = "Marcación ajustada correctamente." });
        }

        [HttpGet("ajustes")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> Ajustes([FromQuery] AjusteFiltroDto filtro) =>
            Responder(await _asistenciaService.GetAjustesAsync(Contexto, filtro));

        private IActionResult Responder<T>(ResultadoAsistencia<T> resultado)
        {
            if (resultado.Prohibido)
                return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = resultado.Error });

            if (resultado.NoEncontrado)
                return NotFound(new { mensaje = resultado.Error });

            if (!resultado.Exito)
                return BadRequest(new { mensaje = resultado.Error });

            return Ok(resultado.Data);
        }
    }
}
