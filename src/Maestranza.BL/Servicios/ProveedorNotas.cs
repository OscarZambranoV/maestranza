using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Maestranza.BL.Servicios;

internal static class ProveedorNotas
{
    private static readonly Regex LineaDir = new(@"^\s*Dirección:\s*(.*)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex LineaCont = new(@"^\s*Contacto:\s*(.*)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public sealed class PartesNotas(string? direccion, string? contacto, string? notasLibres)
    {
        public string? Direccion { get; } = direccion;
        public string? Contacto { get; } = contacto;
        public string? NotasLibres { get; } = notasLibres;
    }

    public static PartesNotas Dividir(string? notasBd)
    {
        if (string.IsNullOrWhiteSpace(notasBd))
        {
            return new PartesNotas(null, null, null);
        }

        var lineas = notasBd.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n', StringSplitOptions.None);
        var tomarIdx = Enumerable.Range(0, lineas.Length).ToHashSet();

        string? dir = null;
        string? cont = null;

        foreach (var i in Enumerable.Range(0, lineas.Length))
        {
            if (!tomarIdx.Contains(i))
            {
                continue;
            }

            var m = LineaDir.Match(lineas[i]);
            if (m.Success && dir is null)
            {
                dir = m.Groups[1].Value.Trim();
                tomarIdx.Remove(i);
                continue;
            }

            var m2 = LineaCont.Match(lineas[i]);
            if (m2.Success && cont is null)
            {
                cont = m2.Groups[1].Value.Trim();
                tomarIdx.Remove(i);
            }
        }

        var restoSb = new StringBuilder();
        for (var i = 0; i < lineas.Length; i++)
        {
            if (!tomarIdx.Contains(i))
            {
                continue;
            }

            if (restoSb.Length > 0)
            {
                restoSb.AppendLine();
            }

            restoSb.Append(lineas[i]);
        }

        var resto = restoSb.ToString().Trim();

        while (resto.StartsWith("\n"))
        {
            resto = resto.TrimStart('\n');
        }

        resto = resto.Trim();
        return new PartesNotas(
            string.IsNullOrWhiteSpace(dir) ? null : dir,
            string.IsNullOrWhiteSpace(cont) ? null : cont,
            string.IsNullOrWhiteSpace(resto) ? null : resto);
    }

    public static string? Fusionar(string? direccion, string? contacto, string? notasLibres)
    {
        static string? TrimOrNull(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        direccion = TrimOrNull(direccion);
        contacto = TrimOrNull(contacto);
        notasLibres = TrimOrNull(notasLibres);

        var sb = new StringBuilder();
        if (direccion is not null)
        {
            sb.Append(CultureInfo.InvariantCulture, $"Dirección: {direccion}");
            sb.AppendLine();
        }

        if (contacto is not null)
        {
            sb.Append(CultureInfo.InvariantCulture, $"Contacto: {contacto}");
            sb.AppendLine();
        }

        if (notasLibres is not null)
        {
            if (sb.Length > 0)
            {
                sb.AppendLine();
            }

            sb.Append(notasLibres);
        }

        var text = sb.ToString().Trim();
        return text.Length > 0 ? text : null;
    }
}
