using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.Services;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api/vacaciones")]
    [Authorize]
    public class VacacionesController : ControllerBase
    {
        private readonly ISolicitudService _solicitudService;

        public VacacionesController(ISolicitudService solicitudService)
        {
            _solicitudService = solicitudService;
        }

        private UsuarioContexto Contexto => new(
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
            User.FindFirst("empleadoId")?.Value,
            User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
            User.FindFirst("nombre")?.Value);

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearVacacionDto dto) =>
            Responder(await _solicitudService.CrearVacacionAsync(Contexto, dto));

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] VacacionFiltroDto filtro) =>
            Responder(await _solicitudService.GetVacacionesAsync(Contexto, filtro));

        [HttpGet("saldo/{empleadoId:length(24)}")]
        public async Task<IActionResult> ConsultarSaldo(string empleadoId) =>
            Responder(await _solicitudService.GetSaldoVacacionesAsync(Contexto, empleadoId));

        [HttpGet("movimientos/{empleadoId:length(24)}")]
        public async Task<IActionResult> ConsultarMovimientos(string empleadoId) =>
            Responder(await _solicitudService.GetMovimientosVacacionesAsync(Contexto, empleadoId));

        [HttpGet("{id:length(24)}")]
        public async Task<IActionResult> ObtenerPorId(string id) =>
            Responder(await _solicitudService.GetVacacionByIdAsync(Contexto, id));

        [HttpPut("{id:length(24)}")]
        public async Task<IActionResult> Actualizar(string id, [FromBody] ActualizarVacacionDto dto) =>
            Responder(await _solicitudService.ActualizarVacacionAsync(Contexto, id, dto));

        [HttpPatch("{id:length(24)}/cancelar")]
        public async Task<IActionResult> Cancelar(string id) =>
            Responder(await _solicitudService.CancelarVacacionAsync(Contexto, id));

        [HttpPatch("{id:length(24)}/aprobar")]
        [Authorize(Roles = "Jefatura,RRHHNomina")]
        public async Task<IActionResult> Aprobar(string id, [FromBody] ResolucionSolicitudDto? dto) =>
            Responder(await _solicitudService.AprobarVacacionAsync(Contexto, id, dto));

        [HttpPatch("{id:length(24)}/rechazar")]
        [Authorize(Roles = "Jefatura,RRHHNomina")]
        public async Task<IActionResult> Rechazar(string id, [FromBody] ResolucionSolicitudDto dto) =>
            Responder(await _solicitudService.RechazarVacacionAsync(Contexto, id, dto));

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
