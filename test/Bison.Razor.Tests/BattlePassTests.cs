using System.Text.Encodings.Web;
using Bison.Core.models;
using Bison.Core.models.BattlePass;
using Bison.Infrastructure;
using Bison.Infrastructure.Repositories;
using Microsoft.AspNetCore.Html;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Bison.Razor.Tests;
public class AuthorBattlePassTests
{
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(50, 0, 50)]
    [InlineData(99, 0, 99)]
    [InlineData(100, 1, 0)]
    [InlineData(150, 1, 50)]
    [InlineData(250, 2, 50)]
    public void AddXpMakesXpIntoTiers(int xp, int expectedTier, int expectedXp)
    {
        var author = new Author();

        author.AddXp(xp);

        Assert.Equal(expectedTier, author.BattlePassTier);
        Assert.Equal(expectedXp, author.CurrentXP);
    }
    [Fact]
    public void AddXpCarriesLeftoverXpOverCalls()
    {
        var author = new Author();

        author.AddXp(60);
        author.AddXp(60);

        Assert.Equal(1, author.BattlePassTier);
        Assert.Equal(20, author.CurrentXP);
    }
    public class BadgeIconTests
{
    private static string Html(IHtmlContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    [Theory]
    [InlineData(UnlockType.Badge1, "💙")]
    [InlineData(UnlockType.Badge2, "❤️")]
    [InlineData(UnlockType.Badge3, "🖤")]
    
    public void RendersOnlyTheBadgeIcon(UnlockType badge, string icon)
    {
        Assert.Equal($"<span title=\"Battle pass badge\">{icon}</span>", Html(BadgeIcon.Render(badge)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(UnlockType.Gif)]
    public void RendersNothingForNonBadges(UnlockType? badge)
    {
        Assert.Equal(string.Empty, Html(BadgeIcon.Render(badge)));
    }
}
}