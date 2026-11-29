using System.Globalization;
using System.Text;

namespace NominaPro.API.Helpers
{
    /*
        Costa Rica usa UTC-6 durante todo el año (no aplica horario de verano).
        Todas las marcas se almacenan en UTC y la lógica de negocio se calcula
        con este desplazamiento fijo para evitar desfases entre servidor y usuario.
    */
    public static class HoraCostaRica
    {
        public static readonly TimeSpan Offset = TimeSpan.FromHours(-6);

        public static DateTime AhoraUtc() => DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

        public static DateTimeOffset AhoraLocal() => DateTimeOffset.UtcNow.ToOffset(Offset);

        public static DateOnly HoyLocal() => DateOnly.FromDateTime(AhoraLocal().DateTime);

        public static DateTimeOffset ToLocal(DateTime valor)
        {
            var utc = valor.Kind switch
            {
                DateTimeKind.Utc => valor,
                DateTimeKind.Local => valor.ToUniversalTime(),
                _ => DateTime.SpecifyKind(valor, DateTimeKind.Utc)
            };

            return new DateTimeOffset(utc).ToOffset(Offset);
        }

        /*
            Convierte una fecha/hora local de Costa Rica a UTC.
            Si el valor ya viene marcado como UTC o Local, se respeta.
        */
        public static DateTime ToUtc(DateTime valor)
        {
            if (valor.Kind == DateTimeKind.Utc) return valor;
            if (valor.Kind == DateTimeKind.Local) return valor.ToUniversalTime();

            var sinZona = DateTime.SpecifyKind(valor, DateTimeKind.Unspecified);
            return new DateTimeOffset(sinZona, Offset).UtcDateTime;
        }

        public static DateOnly FechaLocal(DateTime utc) => DateOnly.FromDateTime(ToLocal(utc).DateTime);

        public static DateTime InicioDiaUtc(DateOnly fecha) =>
            ToUtc(fecha.ToDateTime(TimeOnly.MinValue));

        public static DateTime FinDiaUtcExclusivo(DateOnly fecha) =>
            InicioDiaUtc(fecha.AddDays(1));

        public static string NombreDia(DayOfWeek dia) => dia switch
        {
            DayOfWeek.Monday => "Lunes",
            DayOfWeek.Tuesday => "Martes",
            DayOfWeek.Wednesday => "Miércoles",
            DayOfWeek.Thursday => "Jueves",
            DayOfWeek.Friday => "Viernes",
            DayOfWeek.Saturday => "Sábado",
            DayOfWeek.Sunday => "Domingo",
            _ => string.Empty
        };

        public static string NombreDia(DateOnly fecha) => NombreDia(fecha.DayOfWeek);

        /*
            Normaliza un nombre de día para comparar sin depender de mayúsculas
            ni tildes (por ejemplo "Miercoles" vs "Miércoles").
        */
        public static string NormalizarDia(string? dia)
        {
            if (string.IsNullOrWhiteSpace(dia)) return string.Empty;

            var descompuesto = dia.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(descompuesto.Length);
            foreach (var c in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        public static TimeOnly ParseHora(string? hora, TimeOnly porDefecto)
        {
            if (string.IsNullOrWhiteSpace(hora)) return porDefecto;
            return TimeOnly.TryParse(hora.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var valor)
                ? valor
                : porDefecto;
        }
    }
}
