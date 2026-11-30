using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.Services;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api/horas-extras")]
    [Authorize]
    public class HorasExtrasController : ControllerBase
    {
        private readonly ISolicitudService _solicitudService;

        public HorasExtrasController(ISolicitudService solicitudService)
        {
            _solicitudService = solicitudService;
        }

        private UsuarioContexto Contexto => new(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            User.FindFirst("empleadoId")?.Value,
            User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            User.FindFirst("nombre")?.Value);

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearHoraExtraDto dto) =>
            Responder(await _solicitudService.CrearHoraExtraAsync(Contexto, dto));

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] HoraExtraFiltroDto filtro) =>
            Responder(await _solicitudService.GetHorasExtrasAsync(Contexto, filtro));

        [HttpGet("reporte")]
        public async Task<IActionResult> Reporte([FromQuery] HoraExtraFiltroDto filtro) =>
            Responder(await _solicitudService.GetReporteHorasExtrasAsync(Contexto, filtro));

        [HttpGet("{id:length(24)}")]
        public async Task<IActionResult> ObtenerPorId(string id) =>
            Responder(await _solicitudService.GetHoraExtraByIdAsync(Contexto, id));

        [HttpPut("{id:length(24)}")]
        public async Task<IActionResult> Actualizar(string id, [FromBody] ActualizarHoraExtraDto dto) =>
            Responder(await _solicitudService.ActualizarHoraExtraAsync(Contexto, id, dto));

        [HttpPatch("{id:length(24)}/cancelar")]
        public async Task<IActionResult> Cancelar(string id) =>
            Responder(await _solicitudService.CancelarHoraExtraAsync(Contexto, id));

        [HttpPatch("{id:length(24)}/aprobar")]
        [Authorize(Roles = "Jefatura,RRHHNomina")]
        public async Task<IActionResult> Aprobar(string id, [FromBody] ResolucionSolicitudDto? dto) =>
            Responder(await _solicitudService.AprobarHoraExtraAsync(Contexto, id, dto));

        [HttpPatch("{id:length(24)}/rechazar")]
        [Authorize(Roles = "Jefatura,RRHHNomina")]
        public async Task<IActionResult> Rechazar(string id, [FromBody] ResolucionSolicitudDto dto) =>
            Responder(await _solicitudService.RechazarHoraExtraAsync(Contexto, id, dto));

        private IActionResult Responder<T>(ResultadoSolicitud<T> resultado)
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
