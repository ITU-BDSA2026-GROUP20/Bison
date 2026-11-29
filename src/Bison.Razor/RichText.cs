using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace Bison.Razor;

public static class RichText
{
    public static IHtmlContent Linkify(string text, bool embedGifs)
    {
        var encoded = HtmlEncoder.Default.Encode(text);
        return new HtmlString(Regex.Replace(encoded, @"https?://\S+?(?=[.,!?]*(?:\s|$))", Render));

        string Render(Match m)
        {
            if (embedGifs && Regex.IsMatch(m.Value, @"\.gif(?:[?#]|$)", RegexOptions.IgnoreCase)) return $"<img class=\"gif\" src=\"{m.Value}\" alt=\"gif\">";
            return $"<a href=\"{m.Value}\" target=\"_blank\" rel=\"noopener\">{m.Value}</a>";
        }
    }
}
