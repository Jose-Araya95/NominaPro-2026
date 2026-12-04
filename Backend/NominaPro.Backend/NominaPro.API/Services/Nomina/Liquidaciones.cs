using MongoDB.Bson;
using MongoDB.Driver;
using NominaPro.API.Entities;
using NominaPro.API.Helpers;
using static NominaPro.API.Services.Nomina.CalculoNomina;

namespace NominaPro.API.Services.Nomina;

public sealed record AltaLiquidacion(string EmpleadoId, string MotivoId, DateOnly FechaSalida,
    DateOnly PendienteDesde, bool PreavisoTrabajado, decimal BrutoAnteriorAlSistema, decimal? PromedioDiarioHistorico);

public sealed partial class NominaService
{
    public Task<List<Liquidacion>> ListarLiquidaciones() => repo.Liquidaciones.Find(_ => true).SortByDescending(l => l.FechaSalida).ToListAsync();
    public async Task<Liquidacion> LiquidacionPorId(string id) => await repo.Liquidaciones.Find(l => l.Id == id).FirstOrDefaultAsync()
        ?? throw new ErrorNomina("Liquidación inexistente.",404);

    public async Task<Liquidacion> CrearLiquidacion(AltaLiquidacion dto, string autor)
    {
        if (!ObjectId.TryParse(dto.EmpleadoId,out _) || !ObjectId.TryParse(dto.MotivoId,out _))
            throw new ErrorNomina("Seleccione un empleado y un motivo.");
        var e = await empleados.GetByIdAsync(dto.EmpleadoId);
        var motivo = (await catalogos.GetMotivosLiquidacionAsync()).Find(m => m.Id == dto.MotivoId);
        if (e == null || !e.Activo || motivo == null) throw new ErrorNomina("Empleado inactivo, inexistente o motivo inválido.");
        var ingreso = DateOnly.FromDateTime(e.FechaIngreso);
        if (dto.FechaSalida < ingreso || dto.FechaSalida > HoraCostaRica.HoyLocal() || dto.PendienteDesde < ingreso ||
            dto.PendienteDesde > dto.FechaSalida.AddDays(1) || dto.BrutoAnteriorAlSistema < 0 || dto.PromedioDiarioHistorico is <= 0)
            throw new ErrorNomina("Revise las fechas y los importes históricos.");
        if (await repo.Boletas.Find(b=>b.Detalle.EmpleadoId==e.Id && b.Detalle.Hasta>=dto.PendienteDesde).AnyAsync())
            throw new ErrorNomina("La fecha de salario pendiente se superpone con una boleta aprobada.");
        var l = new Liquidacion { EmpleadoId=e.Id, Nombre=e.Nombre, MotivoId=motivo.Id!, Motivo=motivo.Nombre,
            FechaSalida=dto.FechaSalida, PendienteDesde=dto.PendienteDesde, CreadoPor=autor, PreavisoTrabajado=dto.PreavisoTrabajado,
            BrutoAnteriorAlSistema=dto.BrutoAnteriorAlSistema, PromedioDiarioHistorico=dto.PromedioDiarioHistorico };
        await repo.Transaccion(async s =>
        {
            if (await repo.Boletas.Find(s, b => b.Detalle.EmpleadoId == e.Id && b.Detalle.Hasta >= dto.PendienteDesde).AnyAsync())
                throw new ErrorNomina("Ya existe una boleta para el periodo pendiente.", 409);
            await repo.Liquidaciones.InsertOneAsync(s, l);
        });
        return l;
    }

    public async Task CalcularLiquidacion(string id, UsuarioContexto ctx)
    {
        var l = await LiquidacionPorId(id);
        if (l.Estado != "Borrador") throw Conflicto();
        var e = await empleados.GetByIdAsync(l.EmpleadoId) ?? throw new ErrorNomina("Empleado inexistente.");
        var ley = await catalogos.GetParametrosLeyAsync();
        var historial = await MisBoletas(e.Id);
        if (historial.Any(b=>b.Detalle.Hasta>=l.PendienteDesde)) throw new ErrorNomina("Ya existe una boleta que cubre salario pendiente.",409);
        var ingreso = DateOnly.FromDateTime(e.FechaIngreso);
        var inicioCiclo = new DateOnly(l.FechaSalida.Month==12 ? l.FechaSalida.Year : l.FechaSalida.Year-1,12,1);
        var salarios = historial.Select(b => b.Detalle).ToList();
        decimal pendiente=0, cargas=0, renta=0;
        var baseAguinaldo = l.BrutoAnteriorAlSistema + historial.Where(b=>b.Detalle.Desde>=inicioCiclo && b.Detalle.Hasta<=l.FechaSalida).Sum(b=>b.Detalle.BaseImponible);
        for (var inicio=l.PendienteDesde; inicio<=l.FechaSalida;)
        {
            var finMes = new DateOnly(inicio.Year,inicio.Month,DateTime.DaysInMonth(inicio.Year,inicio.Month));
            var fin = finMes < l.FechaSalida ? finMes : l.FechaSalida;
            var d = await CalcularEmpleado(ctx,e,inicio,fin,ley,historial);
            salarios.Add(d);
            pendiente += d.BaseImponible;
            cargas += Carga(d.BaseImponible,ley);
            renta += d.Renta;
            if (inicio>=inicioCiclo) baseAguinaldo+=d.BaseImponible;
            inicio=fin.AddDays(1);
        }
        var movs = await solicitudes.GetMovimientosVacacionesAsync(ctx,e.Id);
        var vacaciones = await solicitudes.GetVacacionesAsync(ctx,new() { EmpleadoId=e.Id, Estado="Aprobada",
            FechaInicio=ingreso, FechaFin=l.FechaSalida });
        if (!movs.Exito || !vacaciones.Exito) throw new ErrorNomina(movs.Error ?? vacaciones.Error!);
        var parametro = ley.FirstOrDefault(p=>p.Tipo=="Vacaciones" && p.Valor>0) ?? throw new ErrorNomina("Falta el parámetro de vacaciones.");
        var diasServicio = l.FechaSalida.DayNumber-ingreso.DayNumber+1;
        var acumulados = diasServicio*parametro.Valor/350m + movs.Data!.Where(m=>m.Id!="acumulado-tiempo" && m.TipoMovimiento=="Acumulado" && m.Fecha.Date<=l.FechaSalida.ToDateTime(TimeOnly.MaxValue)).Sum(m=>m.Dias);
        var disfrutados = vacaciones.Data!.Sum(v => {
            if (v.FechaFin<=l.FechaSalida) return v.DiasSolicitados;
            return Enumerable.Range(0,l.FechaSalida.DayNumber-v.FechaInicio.DayNumber+1)
                .Count(i=>e.Horario.DiasLaborales.Any(d=>HoraCostaRica.NormalizarDia(d)==HoraCostaRica.NormalizarDia(HoraCostaRica.NombreDia(v.FechaInicio.AddDays(i)))));
        });
        var anterior = l.PromedioDiarioHistorico ?? e.SalarioBase / 30m;
        var inicioSemestre = l.FechaSalida.AddDays(1).AddMonths(-6);
        var inicioVacaciones = l.FechaSalida.AddDays(1 - 350);
        var diario = PromedioDiario(inicioSemestre > ingreso ? inicioSemestre : ingreso, l.FechaSalida, salarios, anterior);
        var diarioVacaciones = PromedioDiario(inicioVacaciones > ingreso ? inicioVacaciones : ingreso, l.FechaSalida, salarios, anterior);
        var responsabilidad = string.Equals(l.Motivo,"Despido con responsabilidad patronal",StringComparison.OrdinalIgnoreCase);
        var indemnizacion = Indemnizacion(ingreso,l.FechaSalida);
        var rubros = new List<Rubro> { new("Salario pendiente",pendiente), new("Vacaciones no disfrutadas",Moneda(Math.Max(0,acumulados-disfrutados)*diarioVacaciones)),
            new("Aguinaldo proporcional",l.FechaSalida.AddDays(1)<ingreso.AddMonths(1) ? 0 : Moneda(baseAguinaldo/12)),
            new("Preaviso",responsabilidad && !l.PreavisoTrabajado ? Moneda(diario*indemnizacion.Preaviso) : 0),
            new("Auxilio de cesantía",responsabilidad ? Moneda(diario*indemnizacion.Cesantia) : 0),
            new("Cargas sociales sobre salario pendiente",cargas,true),new("Renta sobre salario pendiente",renta,true) };
        var r = await repo.Liquidaciones.UpdateOneAsync(x=>x.Id==id && x.Revision==l.Revision,
            Builders<Liquidacion>.Update.Set(x=>x.Rubros,rubros).Inc(x=>x.Revision,1));
        if (r.ModifiedCount==0) throw Conflicto();
    }

    public async Task AprobarLiquidacion(string id,string autor)
    {
        var l = await LiquidacionPorId(id);
        if (l.Estado!="Borrador" || l.Rubros.Count==0) throw Conflicto();
        var archivo=archivos.Guardar(l.Id, "Comprobante de liquidación",l.Nombre,$"{l.FechaSalida:dd/MM/yyyy} · {l.Motivo}",l.Rubros);
        await repo.Transaccion(async s=>{
            if (await repo.Boletas.Find(s,b=>b.Detalle.EmpleadoId==l.EmpleadoId && b.Detalle.Hasta>=l.PendienteDesde).AnyAsync())
                throw new ErrorNomina("El salario pendiente ya está cubierto por una boleta.",409);
            var r=await repo.Liquidaciones.UpdateOneAsync(s,x=>x.Id==id && x.Revision==l.Revision,
                Builders<Liquidacion>.Update.Set(x=>x.Estado,"Aprobada").Set(x=>x.AprobadoPor,autor).Set(x=>x.Archivo,archivo).Inc(x=>x.Revision,1));
            if (r.ModifiedCount==0 || !await empleados.InactivarAsync(l.EmpleadoId,s)) throw Conflicto();
        });
    }

    public async Task PagarLiquidacion(string id,string autor)
    {
        var r=await repo.Liquidaciones.UpdateOneAsync(x=>x.Id==id && x.Estado=="Aprobada",
            Builders<Liquidacion>.Update.Set(x=>x.Estado,"Pagada").Set(x=>x.PagadoPor,autor).Inc(x=>x.Revision,1));
        if (r.ModifiedCount==0) throw Conflicto();
    }
}
