using System.Text;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Genera contenido CSV a partir de cabeceras y filas de texto.
/// </summary>
public static class ExportadorCsv
{
    public static string Generar(IEnumerable<string> cabeceras, IEnumerable<IEnumerable<string>> filas)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", cabeceras.Select(Escapar)));
        foreach (var fila in filas)
            sb.AppendLine(string.Join(",", fila.Select(Escapar)));
        return sb.ToString();
    }

    private static string Escapar(string valor)
    {
        if (valor.Contains(',') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r'))
            return "\"" + valor.Replace("\"", "\"\"") + "\"";
        return valor;
    }
}
