using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace PcCare.Core;

/// <summary>Report export. With mask=true every item marked sensitive is replaced, so the file can be shared.</summary>
public static class Exporter
{
    public const string Masked = "***";

    static string Val(InfoItem i, bool mask) => i.Value is null ? i.Display : (mask && i.Sensitive ? Masked : i.Value);

    public static string ToText(IEnumerable<InfoSection> sections, bool mask)
    {
        var sb = new StringBuilder();
        sb.AppendLine("MahmutCandan PC Care PRO");
        sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        foreach (var s in sections)
        {
            sb.AppendLine().AppendLine("== " + s.Title + " ==");
            foreach (var i in s.Items) sb.AppendLine($"{i.Label}: {Val(i, mask)}");
        }
        return sb.ToString();
    }

    /// <summary>Quotes a CSV cell. Cells that a spreadsheet would run as a formula (= + - @, tab, CR) get a leading apostrophe.</summary>
    public static string Csv(string s)
    {
        if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    public static string TableToCsv(IEnumerable<string> headers, IEnumerable<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(Csv)));
        foreach (var r in rows) sb.AppendLine(string.Join(",", r.Select(c => Csv(c ?? ""))));
        return sb.ToString();
    }

    public static string ToCsv(IEnumerable<InfoSection> sections, bool mask)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Section,Item,Value");
        foreach (var s in sections) foreach (var i in s.Items) sb.AppendLine($"{Csv(s.Title)},{Csv(i.Label)},{Csv(Val(i, mask))}");
        return sb.ToString();
    }

    public static string ToJson(IEnumerable<InfoSection> sections, bool mask)
    {
        var data = sections.Select(s => new
        {
            key = s.Key,
            title = s.Title,
            items = s.Items.Select(i => new { label = i.Label, value = i.Value is null ? null : (mask && i.Sensitive ? Masked : i.Value), known = i.Value is not null, state = i.State.ToString() })
        });
        return JsonSerializer.Serialize(new { product = "MahmutCandan PC Care PRO", generated = DateTime.Now.ToString("s"), masked = mask, sections = data },
            new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public static string ToHtml(IEnumerable<InfoSection> sections, bool mask)
    {
        static string E(string s) => WebUtility.HtmlEncode(s);
        var sb = new StringBuilder();
        sb.Append("<!doctype html><html><head><meta charset=\"utf-8\"><title>MahmutCandan PC Care PRO</title><style>")
          .Append("body{font:14px 'Segoe UI',system-ui,sans-serif;background:#0b1220;color:#eef4fc;margin:0;padding:28px}h1{font-size:22px;margin:0 0 4px}")
          .Append(".m{color:#a3b4ca;font-size:12px;margin-bottom:20px}.g{display:grid;grid-template-columns:repeat(auto-fit,minmax(340px,1fr));gap:14px}")
          .Append(".c{background:#131f30;border:1px solid #25354b;border-radius:14px;padding:18px}h2{font-size:15px;color:#43e4b0;margin:0 0 10px}")
          .Append("table{width:100%;border-collapse:collapse}td{padding:5px 0;border-bottom:1px solid #25354b;vertical-align:top}td:first-child{color:#a3b4ca;width:44%}.u{color:#ffc66d}")
          .Append("</style></head><body><h1>MahmutCandan PC Care PRO</h1><div class=\"m\">").Append(E(DateTime.Now.ToString("yyyy-MM-dd HH:mm"))).Append("</div><div class=\"g\">");
        foreach (var s in sections)
        {
            sb.Append("<div class=\"c\"><h2>").Append(E(s.Title)).Append("</h2><table>");
            foreach (var i in s.Items)
                sb.Append("<tr><td>").Append(E(i.Label)).Append("</td><td").Append(i.Value is null ? " class=\"u\"" : "").Append('>').Append(E(Val(i, mask))).Append("</td></tr>");
            sb.Append("</table></div>");
        }
        sb.Append("</div></body></html>");
        return sb.ToString();
    }
}
