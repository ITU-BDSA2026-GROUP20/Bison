using Bison.Core.models.BattlePass;
using Microsoft.AspNetCore.Html;

namespace Bison.Razor;

public static class BadgeIcon
{
    public static IHtmlContent Render(UnlockType? badge)
    {
        var icon = badge switch { UnlockType.Badge1 => "💙;", UnlockType.Badge2 => "❤️", UnlockType.Badge3 => "🖤", _ => null };
        if (icon is null) return HtmlString.Empty;

        return new HtmlString($"<span title=\"Battle pass badge\">{icon}</span>");
    }
}
