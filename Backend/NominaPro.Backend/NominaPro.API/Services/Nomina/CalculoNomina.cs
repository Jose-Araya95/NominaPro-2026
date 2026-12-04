using NominaPro.API.Entities;
using NominaPro.API.Helpers;
using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.DTOs.Empleados;
using NominaPro.API.DTOs.Asistencia;

namespace NominaPro.API.Services.Nomina;

public sealed class ErrorNomina(string mensaje, int codigo = 400) : Exception(mensaje)
{
    public int Codigo { get; } = codigo;
}

public static class CalculoNomina
{
    public static decimal Moneda(decimal monto) => Math.Round(monto, 2, MidpointRounding.AwayFromZero);

    // Dos quincenas de quince días. El último día natural cierra el mes comercial.
    public static int DiasSalariales(DateOnly inicio, DateOnly fin)
    {
        if (fin < inicio) return 0;
        var ultimo = DateTime.DaysInMonth(fin.Year, fin.Month);
        var diaFinal = fin.Day == ultimo ? 30 : Math.Min(30, fin.Day);
        return Math.Max(0, diaFinal - Math.Min(inicio.Day - 1, 30) );
    }

    // Los tramos parciales de una boleta conservan su remuneración diaria media.
    public static decimal PromedioDiario(DateOnly desde, DateOnly hasta, IEnumerable<DetallePlanilla> historial,
        decimal diarioPrevio)
    {
        var cursor = desde;
        decimal salarios = 0;
        int dias = 0;
        foreach (var detalle in historial.OrderBy(d => d.Desde))
        {
            var inicio = detalle.Desde > cursor ? detalle.Desde : cursor;
            var fin = detalle.Hasta < hasta ? detalle.Hasta : hasta;
            if (fin < inicio) continue;
            var sinHistorial = DiasEntre(cursor, inicio.AddDays(-1));
            var cubiertos = DiasEntre(inicio, fin);
            var diasBoleta = DiasEntre(detalle.Desde, detalle.Hasta);
            salarios += diarioPrevio * sinHistorial + detalle.BaseImponible * cubiertos / Math.Max(1, diasBoleta);
            dias += sinHistorial + cubiertos;
            cursor = fin.AddDays(1);
        }
        var restantes = DiasEntre(cursor, hasta);
        dias += restantes;
        return dias == 0 ? diarioPrevio : (salarios + diarioPrevio * restantes) / dias;
    }

    private static int DiasEntre(DateOnly inicio, DateOnly fin)
    {
        int total = 0;
        while (inicio <= fin)
        {
            var finMes = new DateOnly(inicio.Year, inicio.Month, DateTime.DaysInMonth(inicio.Year, inicio.Month));
            var ultimo = fin < finMes ? fin : finMes;
            total += DiasSalariales(inicio, ultimo);
            inicio = ultimo.AddDays(1);
        }
        return total;
    }

    public static decimal Impuesto(decimal baseMensual, IEnumerable<ParametroLey> parametros)
    {
        var tramos = parametros.Where(p => p.Tipo == "ImpuestoRenta").OrderBy(p => p.LimiteInferior).ToList();
        if (tramos.Count == 0 || tramos[^1].LimiteSuperior.HasValue)
            throw new ErrorNomina("Revise los tramos de renta del catálogo.");
        decimal impuesto = 0, limite = 0;
        foreach (var tramo in tramos)
        {
            if (tramo.LimiteInferior != limite || tramo.Valor is < 0 or > 100 ||
                (tramo.LimiteSuperior.HasValue && tramo.LimiteSuperior.Value <= limite))
                throw new ErrorNomina("Los tramos de renta deben ser continuos y sus tasas válidas.");
            impuesto += Math.Max(0, Math.Min(baseMensual, tramo.LimiteSuperior ?? baseMensual) - limite) * tramo.Valor / 100;
            limite = tramo.LimiteSuperior ?? decimal.MaxValue;
        }
        return Moneda(impuesto);
    }

    public static decimal Carga(decimal bruto, List<ParametroLey> parametros)
    {
        var cargas = parametros.Where(p => p.Tipo == "CargaSocial").ToList();
        if (cargas.Count == 0 || cargas.Any(p => p.Valor < 0) || cargas.Sum(p => p.Valor) > 100)
            throw new ErrorNomina("Revise las cargas sociales en el catálogo.");
        return Moneda(bruto * cargas.Sum(p => p.Valor) / 100);
    }

    public static (int Preaviso, decimal Cesantia) Indemnizacion(DateOnly ingreso, DateOnly salida)
    {
        var fin = salida.AddDays(1);
        if (fin < ingreso.AddMonths(3)) return (0, 0);
        if (fin <= ingreso.AddMonths(6)) return (7, 7);
        if (fin < ingreso.AddYears(1)) return (15, 14);
        var anos = fin.Year - ingreso.Year;
        if (ingreso.AddYears(anos) > fin) anos--;
        if (fin > ingreso.AddYears(anos).AddMonths(6)) anos++;
        decimal[] tabla = [19.5m,20,20.5m,21,21.24m,21.5m,22,22,22,21.5m,21,20.5m,20];
        return (30, Math.Min(8, anos) * tabla[Math.Min(anos, tabla.Length) - 1]);
    }

    public static decimal FraccionPermiso(RegistroAsistenciaDto dia, IEnumerable<PermisoResponseDto> permisos)
    {
        if (dia.Estado is "Feriado" or "NoLaboral") return 0;
        var inicio = HoraCostaRica.ToUtc(dia.Fecha.ToDateTime(TimeOnly.Parse(dia.HorarioEntrada)));
        var fin = HoraCostaRica.ToUtc(dia.Fecha.ToDateTime(TimeOnly.Parse(dia.HorarioSalida)));
        if (fin <= inicio) fin = fin.AddDays(1);
        double minutos = 0;
        var cursor = inicio;
        foreach (var p in permisos.Where(p => !p.ConGoceSalario).OrderBy(p => p.FechaHoraInicio))
        {
            var a = p.FechaHoraInicio > cursor ? p.FechaHoraInicio : cursor;
            var b = p.FechaHoraFin < fin ? p.FechaHoraFin : fin;
            if (b <= a) continue;
            minutos += (b - a).TotalMinutes;
            cursor = b;
        }
        return (decimal)(minutos / (fin - inicio).TotalMinutes);
    }
}
