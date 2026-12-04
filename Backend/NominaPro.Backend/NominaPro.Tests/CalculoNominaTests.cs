using NominaPro.API.DTOs.Asistencia;
using NominaPro.API.DTOs.Solicitudes;
using NominaPro.API.Entities;
using NominaPro.API.Services.Nomina;

namespace NominaPro.Tests;

public class CalculoNominaTests
{
    [Theory]
    [InlineData(2026, 2, 1, 28, 30)]
    [InlineData(2024, 2, 16, 29, 15)]
    [InlineData(2026, 3, 16, 31, 15)]
    [InlineData(2026, 9, 1, 15, 15)]
    [InlineData(2026, 9, 10, 15, 6)]
    public void DiasDelPeriodo(int ano, int mes, int inicio, int fin, int esperados)
    {
        Assert.Equal(esperados, CalculoNomina.DiasSalariales(new(ano, mes, inicio), new(ano, mes, fin)));
    }

    [Theory]
    [InlineData(500, 0)]
    [InlineData(1000, 0)]
    [InlineData(1500, 50)]
    [InlineData(2200, 140)]
    public void RentaMarginal(int salario, int esperado)
    {
        ParametroLey[] tramos = [
            new() { Tipo="ImpuestoRenta", LimiteInferior=0, LimiteSuperior=1000, Valor=0 },
            new() { Tipo="ImpuestoRenta", LimiteInferior=1000, LimiteSuperior=2000, Valor=10 },
            new() { Tipo="ImpuestoRenta", LimiteInferior=2000, Valor=20 }
        ];
        Assert.Equal(esperado, CalculoNomina.Impuesto(salario, tramos));
    }

    [Fact]
    public void ElPromedioPonderaSalarioDevengadoYAntiguedadSinBoletas()
    {
        var boleta = new DetallePlanilla { Desde = new(2026, 2, 1), Hasta = new(2026, 2, 28), BaseImponible = 900000 };
        Assert.Equal(25000m, CalculoNomina.PromedioDiario(new(2026, 1, 1), new(2026, 2, 28), [boleta], 20000));
        Assert.Equal(30000m, CalculoNomina.PromedioDiario(new(2026, 2, 16), new(2026, 2, 28), [boleta], 20000));
    }

    [Fact]
    public void CatalogoIncompletoImpideCalcular()
    {
        Assert.Throws<ErrorNomina>(() => CalculoNomina.Impuesto(1000, []));
        Assert.Throws<ErrorNomina>(() => CalculoNomina.Carga(1000, []));
    }

    [Theory]
    [InlineData(2, 0, 0)]
    [InlineData(4, 7, 7)]
    [InlineData(8, 15, 14)]
    [InlineData(24, 30, 40)]
    [InlineData(180, 30, 160)]
    public void IndemnizacionPorAntiguedad(int meses, int diasPreaviso, int diasCesantia)
    {
        var ingreso = new DateOnly(2010, 1, 1);
        var dias = CalculoNomina.Indemnizacion(ingreso, ingreso.AddMonths(meses).AddDays(-1));
        Assert.Equal(diasPreaviso, dias.Preaviso);
        Assert.Equal(diasCesantia, dias.Cesantia);
    }

    [Fact]
    public void PermisosSeLimitanAlTurnoSinDuplicarHoras()
    {
        var dia = new RegistroAsistenciaDto { Fecha = new(2026, 11, 5), HorarioEntrada = "08:00", HorarioSalida = "16:00", Estado = "Completa" };
        var inicio = new DateTime(2026, 11, 5, 14, 0, 0, DateTimeKind.Utc);
        PermisoResponseDto[] permisos = [
            new() { FechaHoraInicio=inicio.AddHours(-2), FechaHoraFin=inicio.AddHours(3) },
            new() { FechaHoraInicio=inicio.AddHours(1), FechaHoraFin=inicio.AddHours(4) },
            new() { FechaHoraInicio=inicio.AddHours(4), FechaHoraFin=inicio.AddHours(6), ConGoceSalario=true }
        ];
        Assert.Equal(0.5m, CalculoNomina.FraccionPermiso(dia, permisos));
        dia.Estado = "Feriado";
        Assert.Equal(0m, CalculoNomina.FraccionPermiso(dia, permisos));
    }
}
