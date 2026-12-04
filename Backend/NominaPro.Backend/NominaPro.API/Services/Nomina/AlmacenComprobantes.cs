using System.Globalization;
using System.Security.Cryptography;
using NominaPro.API.Entities;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace NominaPro.API.Services.Nomina;

public sealed class AlmacenComprobantes
{
    private readonly string _directorio;
    public AlmacenComprobantes(IConfiguration config, IWebHostEnvironment entorno)
    {
        _directorio = Path.GetFullPath(config["Nomina:StoragePath"] ??
            Path.Combine(entorno.ContentRootPath, "App_Data", "comprobantes"));
        GlobalFontSettings.FontResolver ??= new FuenteComprobante();
    }

    public string Guardar(string documentoId, string titulo, string empleado, string periodo, List<Rubro> rubros)
    {
        var contenido = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new { documentoId, titulo, empleado, periodo, rubros });
        var referencia = Convert.ToHexString(SHA256.HashData(contenido)) + ".pdf";
        var destino = Path.Combine(_directorio, referencia);
        if (File.Exists(destino)) return referencia;
        using var pdf = new PdfDocument();
        pdf.Info.Title = titulo;
        var pagina = pdf.AddPage();
        using (var lienzo = XGraphics.FromPdfPage(pagina))
        {
            var fuente = new XFont("Nomina", 11);
            var grande = new XFont("Nomina", 20);
            var cultura = CultureInfo.GetCultureInfo("es-CR");
            lienzo.DrawString("NóminaPro", fuente, XBrushes.DarkSlateGray, 45, 52);
            lienzo.DrawString(titulo, grande, XBrushes.Black, 45, 92);
            lienzo.DrawString(empleado, fuente, XBrushes.Black, 45, 119);
            lienzo.DrawString(periodo, fuente, XBrushes.Black, 45, 140);
            int y = 177;
            foreach (var r in rubros)
            {
                lienzo.DrawString(r.Concepto, fuente, XBrushes.Black, 45, y);
                var monto = (r.Deduccion ? -r.Monto : r.Monto).ToString("N2", cultura);
                lienzo.DrawString(monto, fuente, XBrushes.Black, new XRect(330, y-14, 200, 18), XStringFormats.CenterRight);
                y += 22;
            }
            lienzo.DrawLine(XPens.Gray, 45, y, 530, y);
            var neto = rubros.Sum(r => r.Deduccion ? -r.Monto : r.Monto);
            lienzo.DrawString("Total neto (CRC)    " + neto.ToString("N2", cultura), fuente, XBrushes.Black, 45, y+25);
        }
        using var memoria = new MemoryStream();
        pdf.Save(memoria, false);
        var datos = memoria.ToArray();
        Directory.CreateDirectory(_directorio);
        var temporal = Path.Combine(_directorio, Path.GetRandomFileName());
        try
        {
            File.WriteAllBytes(temporal, datos);
            File.Move(temporal, destino, true);
        }
        finally { File.Delete(temporal); }
        return referencia;
    }

    public byte[] Leer(string referencia) => File.ReadAllBytes(Path.Combine(_directorio, Path.GetFileName(referencia)));

    private sealed class FuenteComprobante : IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) => new("regular");
        public byte[] GetFont(string faceName)
        {
            string[] rutas = [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "/System/Library/Fonts/Supplemental/Arial.ttf"];
            var archivo = rutas.FirstOrDefault(File.Exists) ?? throw new InvalidOperationException("Instale Arial o DejaVu Sans para generar comprobantes.");
            return File.ReadAllBytes(archivo);
        }
    }
}
