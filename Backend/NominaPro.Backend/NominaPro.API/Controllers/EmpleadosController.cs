using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NominaPro.API.DTOs.Empleados;
using NominaPro.API.Services.Interfaces;

namespace NominaPro.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EmpleadosController : ControllerBase
    {
        private readonly IEmpleadoService _empleadoService;

        public EmpleadosController(IEmpleadoService empleadoService)
        {
            _empleadoService = empleadoService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() =>
            Ok(await _empleadoService.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(string id)
        {
            var emp = await _empleadoService.GetByIdAsync(id);
            return emp == null ? NotFound(new { mensaje = "Empleado no encontrado." }) : Ok(emp);
        }

        [HttpPost]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> Create([FromBody] CreateEmpleadoDto dto)
        {
            var (empleado, error) = await _empleadoService.CreateAsync(dto);
            if (error != null) return BadRequest(new { mensaje = error });
            return CreatedAtAction(nameof(GetById), new { id = empleado!.Id }, empleado);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateEmpleadoDto dto)
        {
            var (success, error) = await _empleadoService.UpdateAsync(id, dto);
            if (error != null) return BadRequest(new { mensaje = error });
            return success ? NoContent() : NotFound();
        }

        [HttpPatch("{id}/inactivar")]
        [Authorize(Roles = "RRHHNomina")]
        public async Task<IActionResult> Inactivar(string id)
        {
            var success = await _empleadoService.InactivarAsync(id);
            return success ? NoContent() : NotFound(new { mensaje = "Empleado no encontrado." });
        }
    }
}