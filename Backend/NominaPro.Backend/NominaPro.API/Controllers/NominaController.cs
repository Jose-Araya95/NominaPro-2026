using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MongoDB.Driver;
using NominaPro.API.Services;
using NominaPro.API.Services.Nomina;

namespace NominaPro.API.Controllers;

public sealed class ErroresNominaAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        var (codigo, mensaje) = context.Exception switch
        {
            ErrorNomina e => (e.Codigo, e.Message),
            MongoWriteException e when e.WriteError.Category == ServerErrorCategory.DuplicateKey => (409, "Ya existe un registro para el periodo o empleado."),
            _ => (0, "")
        };
        if (codigo == 0) return;
        context.Result = new ObjectResult(new { mensaje }) { StatusCode = codigo };
        context.ExceptionHandled = true;
    }
}

public sealed record AltaPlanilla(DateOnly Desde, string Frecuencia);

public sealed class IdNominaAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ActionArguments.TryGetValue("id", out var id) && !MongoDB.Bson.ObjectId.TryParse(id as string, out _))
            context.Result = new BadRequestObjectResult(new { mensaje = "Identificador inválido." });
    }
}

[ApiController, Route("api"), Authorize, ErroresNomina, IdNomina]
public sealed class NominaController(NominaService servicio, AlmacenComprobantes archivos) : ControllerBase
{
    private UsuarioContexto Contexto => new(User.FindFirstValue(ClaimTypes.NameIdentifier)!, User.FindFirstValue("empleadoId"),
        User.FindFirstValue(ClaimTypes.Role)!, User.FindFirstValue("nombre"));

    [HttpGet("planillas"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> Planillas() => Ok(await servicio.ListarPlanes());

    [HttpPost("planillas"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> Crear(AltaPlanilla dto)
    {
        var p = await servicio.CrearPlan(dto.Desde, dto.Frecuencia, Contexto.UsuarioId);
        return CreatedAtAction(nameof(Planilla), new { id = p.Id }, p);
    }

    [HttpGet("planillas/{id:length(24)}"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> Planilla(string id) => Ok(new { planilla = await servicio.Plan(id), detalles = await servicio.Detalles(id) });

    [HttpPost("planillas/{id:length(24)}/calcular"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> CalcularPlan(string id) { await servicio.CalcularPlan(id, Contexto); return NoContent(); }

    [HttpPatch("planillas/{id:length(24)}/aprobar"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> AprobarPlan(string id) { await servicio.AprobarPlan(id, Contexto.UsuarioId); return NoContent(); }

    [HttpPatch("planillas/{id:length(24)}/pagar"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> PagarPlan(string id) { await servicio.PagarPlan(id, Contexto.UsuarioId); return NoContent(); }

    [HttpGet("planillas/reporte"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> Reporte(DateOnly? desde, DateOnly? hasta, string? departamentoId) => Ok(await servicio.Reporte(desde, hasta, departamentoId));

    [HttpGet("boletas/mis-boletas")]
    public async Task<IActionResult> MisBoletas() => Ok(await servicio.MisBoletas(Contexto.EmpleadoId ?? ""));

    [HttpGet("boletas/{id}")]
    public async Task<IActionResult> Boleta(string id) => Ok(await servicio.Boleta(id, Contexto));

    [HttpGet("boletas/{id}/pdf")]
    public async Task<IActionResult> PdfBoleta(string id) =>
        File(archivos.Leer((await servicio.Boleta(id, Contexto)).Archivo), "application/pdf", $"boleta-{id}.pdf");

    [HttpGet("liquidaciones"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> Liquidaciones() => Ok(await servicio.ListarLiquidaciones());

    [HttpPost("liquidaciones"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> CrearLiquidacion(AltaLiquidacion dto)
    {
        var l = await servicio.CrearLiquidacion(dto, Contexto.UsuarioId);
        return CreatedAtAction(nameof(Liquidacion), new { id = l.Id }, l);
    }

    [HttpGet("liquidaciones/{id:length(24)}"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> Liquidacion(string id) => Ok(await servicio.LiquidacionPorId(id));

    [HttpPost("liquidaciones/{id:length(24)}/calcular"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> CalcularLiquidacion(string id) { await servicio.CalcularLiquidacion(id, Contexto); return NoContent(); }

    [HttpPatch("liquidaciones/{id:length(24)}/aprobar"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> AprobarLiquidacion(string id) { await servicio.AprobarLiquidacion(id, Contexto.UsuarioId); return NoContent(); }

    [HttpPatch("liquidaciones/{id:length(24)}/pagar"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> PagarLiquidacion(string id) { await servicio.PagarLiquidacion(id, Contexto.UsuarioId); return NoContent(); }

    [HttpGet("liquidaciones/{id:length(24)}/pdf"), Authorize(Roles = "RRHHNomina")]
    public async Task<IActionResult> PdfLiquidacion(string id)
    {
        var l = await servicio.LiquidacionPorId(id);
        if (l.Archivo == null) return Conflict(new { mensaje = "Apruebe la liquidación para emitir el comprobante." });
        return File(archivos.Leer(l.Archivo), "application/pdf", $"liquidacion-{id}.pdf");
    }
}
