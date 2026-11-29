using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;

namespace Bison.Razor;

public static class RichText
{
    public static IHtmlContent Linkify(string text)
    {
        var encoded = HtmlEncoder.Default.Encode(text);
        return new HtmlString(Regex.Replace(encoded, @"https?://\S+?(?=[.,!?]*(?:\s|$))", m => $"<a href=\"{m.Value}\" target=\"_blank\" rel=\"noopener\">{m.Value}</a>"));
    }
}
