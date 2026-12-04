using MongoDB.Driver;
using NominaPro.API.Repositories;
using NominaPro.API.Entities;
using NominaPro.API.Helpers;
using NominaPro.API.DTOs.Empleados;
using NominaPro.API.Services.Interfaces;
using static NominaPro.API.Services.Nomina.CalculoNomina;

namespace NominaPro.API.Services.Nomina;

public sealed partial class NominaService(NominaRepository repo, IEmpleadoService empleados, ICatalogoService catalogos,
    IAsistenciaService asistencia, ISolicitudService solicitudes, AlmacenComprobantes archivos)
{
    private static ErrorNomina Conflicto() => new("El registro cambió o su estado impide esta operación. Actualice la consulta.", 409);

    public Task<List<Planilla>> ListarPlanes() => repo.Planes.Find(_ => true).SortByDescending(p => p.Desde).ToListAsync();
    public async Task<Planilla> Plan(string id) => await repo.Planes.Find(p => p.Id == id).FirstOrDefaultAsync() ?? throw new ErrorNomina("Planilla inexistente.",404);
    public Task<List<DetallePlanilla>> Detalles(string id) => repo.Detalles.Find(d => d.PlanillaId == id).SortBy(d => d.Nombre).ToListAsync();
    public Task<List<BoletaPago>> MisBoletas(string empleado) => repo.Boletas.Find(b => b.Detalle.EmpleadoId == empleado).SortByDescending(b => b.Detalle.Desde).ToListAsync();
    public async Task<BoletaPago> Boleta(string id, UsuarioContexto usuario) =>
        await repo.Boletas.Find(b => b.Id == id && (usuario.Rol == "RRHHNomina" || b.Detalle.EmpleadoId == usuario.EmpleadoId)).FirstOrDefaultAsync()
            ?? throw new ErrorNomina("Boleta inexistente.", 404);

    public async Task<Planilla> CrearPlan(DateOnly desde, string frecuencia, string autor)
    {
        if (desde.Year is < 2000 or > 2100 || !(desde.Day == 1 || (frecuencia == "Quincenal" && desde.Day == 16)) ||
            frecuencia is not ("Mensual" or "Quincenal")) throw new ErrorNomina("Seleccione un inicio de mes o de quincena válido.");
        var finMes = new DateOnly(desde.Year, desde.Month, DateTime.DaysInMonth(desde.Year, desde.Month));
        var mes = desde.ToString("yyyy-MM");
        var plan = new Planilla { CreadoPor = autor, Desde = desde, Frecuencia = frecuencia,
            Hasta = frecuencia == "Quincenal" && desde.Day == 1 ? desde.AddDays(14) : finMes,
            Quincenas = frecuencia == "Mensual" ? [mes+"-1",mes+"-2"] : [mes+(desde.Day == 1 ? "-1" : "-2")] };
        await repo.Planes.InsertOneAsync(plan);
        return plan;
    }

    private async Task<DetallePlanilla> CalcularEmpleado(UsuarioContexto ctx, EmpleadoResponseDto e, DateOnly inicio,
        DateOnly fin, List<ParametroLey> ley, List<BoletaPago> previas)
    {
        var ingreso = DateOnly.FromDateTime(e.FechaIngreso);
        var desde = ingreso > inicio ? ingreso : inicio;
        var diario = e.SalarioBase / 30m;
        var registros = await asistencia.GetAsistenciaEmpleadoAsync(ctx, e.Id, new() { FechaInicio=desde, FechaFin=fin });
        var extras = await solicitudes.GetHorasExtrasAsync(ctx, new() { EmpleadoId=e.Id, FechaInicio=desde, FechaFin=fin, Estado="Aprobada" });
        var permisos = await solicitudes.GetPermisosAsync(ctx, new() { EmpleadoId=e.Id, FechaInicio=desde, FechaFin=fin, Estado="Aprobada" });
        var vacaciones = await solicitudes.GetVacacionesAsync(ctx, new() { EmpleadoId=e.Id, FechaInicio=desde, FechaFin=fin, Estado="Aprobada" });
        if (!registros.Exito || !extras.Exito || !permisos.Exito || !vacaciones.Exito)
            throw new ErrorNomina(registros.Error ?? extras.Error ?? permisos.Error ?? vacaciones.Error ?? "No se pudo consultar el periodo.");
        var dias = registros.Data!;
        var basePeriodo = Moneda(diario * DiasSalariales(desde,fin));
        var ausencias = Math.Min(basePeriodo, Moneda(diario * dias.Count(d => d.Estado == "Ausente")));
        var sinGoce = Math.Min(basePeriodo - ausencias, Moneda(diario * dias.Sum(d => FraccionPermiso(d, permisos.Data!))));
        var extra = Moneda(extras.Data!.Sum(h => h.MontoCalculado));
        var bruto = basePeriodo + extra - ausencias - sinGoce;
        var anterioresMes = previas.Where(b => b.Detalle.Desde.Year == desde.Year && b.Detalle.Desde.Month == desde.Month && b.Detalle.Hasta < desde).ToList();
        var renta = Impuesto(bruto + anterioresMes.Sum(b => b.Detalle.BaseImponible), ley) - anterioresMes.Sum(b => b.Detalle.Renta);
        return new() { EmpleadoId=e.Id, Nombre=e.Nombre, Departamento=e.DepartamentoNombre, DepartamentoId=e.DepartamentoId,
            Desde=desde, Hasta=fin, BaseImponible=bruto, Renta=renta,
            DiasVacaciones=dias.Count(d => d.Estado is not ("NoLaboral" or "Feriado") && vacaciones.Data!.Any(v => v.FechaInicio<=d.Fecha && v.FechaFin>=d.Fecha)),
            Rubros=[new("Salario del periodo",basePeriodo), new("Horas extras aprobadas",extra),
                new("Ausencias injustificadas",ausencias,true), new("Permisos sin goce",sinGoce,true),
                new("Cargas sociales",Carga(bruto,ley),true), new("Impuesto sobre la renta",renta,true)] };
    }

    public async Task CalcularPlan(string id, UsuarioContexto ctx)
    {
        var p = await Plan(id);
        if (p.Estado is not ("Borrador" or "Calculada")) throw Conflicto();
        if (p.Hasta >= HoraCostaRica.HoyLocal()) throw new ErrorNomina("El periodo debe haber concluido.");
        if (p.Desde.Day == 16 && !await repo.Planes.Find(x => x.Hasta == p.Desde.AddDays(-1) && (x.Estado == "Aprobada" || x.Estado == "Pagada")).AnyAsync())
            throw new ErrorNomina("Apruebe la primera quincena antes de calcular la segunda.");
        var ley = await catalogos.GetParametrosLeyAsync();
        var equipo = await empleados.GetActivosAsync();
        var bajas = await repo.Liquidaciones.Find(l => l.FechaSalida <= p.Hasta).ToListAsync();
        var lineas = new List<DetallePlanilla>();
        foreach (var e in equipo.Where(e => DateOnly.FromDateTime(e.FechaIngreso) <= p.Hasta))
        {
            var baja = bajas.Find(l => l.EmpleadoId == e.Id);
            var fin = baja != null ? baja.PendienteDesde.AddDays(-1) : p.Hasta;
            if (fin < p.Desde || fin < DateOnly.FromDateTime(e.FechaIngreso)) continue;
            var linea = await CalcularEmpleado(ctx,e,p.Desde,fin,ley,await MisBoletas(e.Id));
            linea.PlanillaId = id;
            lineas.Add(linea);
        }
        if (lineas.Count == 0) throw new ErrorNomina("El periodo no contiene empleados por pagar.");
        await repo.Transaccion(async s => {
            var r = await repo.Planes.UpdateOneAsync(s,x => x.Id == id && x.Revision == p.Revision,
                Builders<Planilla>.Update.Set(x => x.Estado,"Calculada").Inc(x => x.Revision,1));
            if (r.ModifiedCount == 0) throw Conflicto();
            await repo.Detalles.DeleteManyAsync(s,d => d.PlanillaId == id);
            await repo.Detalles.InsertManyAsync(s,lineas);
        });
    }

    public async Task AprobarPlan(string id, string autor)
    {
        var p = await Plan(id);
        if (p.Estado != "Calculada") throw Conflicto();
        var lineas = await Detalles(id);
        await repo.Transaccion(async s => {
            var r = await repo.Planes.UpdateOneAsync(s,x => x.Id == id && x.Revision == p.Revision,
                Builders<Planilla>.Update.Set(x => x.Estado,"Aprobada").Set(x => x.AprobadoPor,autor).Inc(x => x.Revision,1));
            if (r.ModifiedCount == 0) throw Conflicto();
            foreach (var linea in lineas)
                if (await repo.Liquidaciones.Find(s,l => l.EmpleadoId == linea.EmpleadoId && l.PendienteDesde <= linea.Hasta && l.FechaSalida >= linea.Desde).AnyAsync())
                    throw new ErrorNomina("Una liquidación cubre parte del periodo. Recalcule la planilla.",409);
            var recibos = lineas.Select(d => new BoletaPago { Id = d.Id, Detalle = d,
                Archivo = archivos.Guardar(d.Id, "Boleta de pago", d.Nombre, $"{d.Desde:dd/MM/yyyy} – {d.Hasta:dd/MM/yyyy}", d.Rubros) }).ToList();
            await repo.Boletas.InsertManyAsync(s,recibos);
        });
    }

    public async Task PagarPlan(string id, string autor)
    {
        var r = await repo.Planes.UpdateOneAsync(p => p.Id == id && p.Estado == "Aprobada",
            Builders<Planilla>.Update.Set(p => p.Estado,"Pagada").Set(p => p.PagadoPor,autor).Inc(p => p.Revision,1));
        if (r.ModifiedCount == 0) throw Conflicto();
    }

    public async Task<object> Reporte(DateOnly? desde, DateOnly? hasta, string? departamentoId)
    {
        if (desde > hasta) throw new ErrorNomina("El rango de fechas es inválido.");
        var f = Builders<BoletaPago>.Filter.Empty;
        if (desde.HasValue) f &= Builders<BoletaPago>.Filter.Gte(b=>b.Detalle.Desde,desde.Value);
        if (hasta.HasValue) f &= Builders<BoletaPago>.Filter.Lte(b=>b.Detalle.Hasta,hasta.Value);
        if (!string.IsNullOrEmpty(departamentoId)) f &= Builders<BoletaPago>.Filter.Eq(b=>b.Detalle.DepartamentoId,departamentoId);
        return (await repo.Boletas.Find(f).ToListAsync()).Select(b=>b.Detalle)
            .GroupBy(d=>new { d.PlanillaId,d.DepartamentoId,d.Departamento })
            .Select(g=>new { g.Key.PlanillaId,g.Key.DepartamentoId,g.Key.Departamento, Desde=g.Min(d=>d.Desde), Hasta=g.Max(d=>d.Hasta),
                Empleados=g.Count(), Ingresos=g.Sum(d=>d.Rubros.Where(r=>!r.Deduccion).Sum(r=>r.Monto)),
                Deducciones=g.Sum(d=>d.Rubros.Where(r=>r.Deduccion).Sum(r=>r.Monto)), Neto=g.Sum(d=>d.Neto) })
            .OrderByDescending(g=>g.Desde).ThenBy(g=>g.Departamento).ToList();
    }
}
