using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaPro.API.DTOs.Usuarios;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "RRHHNomina")]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        private string UsuarioActualId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        [HttpGet]
        public async Task<IActionResult> GetAll() =>
            Ok(await _usuarioService.GetAllAsync());

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUsuarioDto dto)
        {
            var (usuario, error) = await _usuarioService.CreateAsync(dto);
            if (error != null) return BadRequest(new { mensaje = error });
            return Ok(usuario);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateUsuarioDto dto)
        {
            var (success, error) = await _usuarioService.UpdateAsync(id, dto, UsuarioActualId);
            if (error != null) return BadRequest(new { mensaje = error });
            return success ? NoContent() : NotFound();
        }

        [HttpPatch("{id}/estado")]
        public async Task<IActionResult> CambiarEstado(string id, [FromBody] CambiarEstadoUsuarioDto dto)
        {
            var (success, error) = await _usuarioService.CambiarEstadoAsync(id, dto.Activo, UsuarioActualId);
            if (error != null) return BadRequest(new { mensaje = error });
            return success ? NoContent() : NotFound();
        }
    }
}