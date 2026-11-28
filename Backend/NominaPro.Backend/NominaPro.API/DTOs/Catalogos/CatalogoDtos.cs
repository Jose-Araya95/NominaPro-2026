using System.ComponentModel.DataAnnotations;

namespace NominaPro.API.DTOs.Catalogos
{
    public class DepartamentoDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class TipoPermisoDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class TipoHoraExtraDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;

        [Range(0.01, 10.0, ErrorMessage = "El recargo debe ser mayor a 0 (ej. 1.5 o 2.0).")]
        public decimal Recargo { get; set; }
    }

    public class MotivoLiquidacionDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
    }

    public class FeriadoDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La fecha es obligatoria.")]
        public DateTime Fecha { get; set; }
    }

    public class ParametroLeyDto
    {
        [Required(ErrorMessage = "El tipo de parámetro es obligatorio.")]
        public string Tipo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre del parámetro es obligatorio.")]
        public string Nombre { get; set; } = string.Empty;

        public decimal Valor { get; set; }
        public decimal? LimiteInferior { get; set; }
        public decimal? LimiteSuperior { get; set; }
    }
}