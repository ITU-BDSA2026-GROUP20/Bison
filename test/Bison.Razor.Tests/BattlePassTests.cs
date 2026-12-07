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
// The real initializer runs migrations, so it needs a database that has NOT been EnsureCreated.
public class BattlePassInitializerTests
{
    [Fact]
    public async Task InitializeSeedsItemsExactlyOnce()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new Database(new DbContextOptionsBuilder<Database>().UseSqlite(connection).Options);
        var initializer = new BattlePassInitializer(db);

        await initializer.InitializeAsync();
        int afterFirstRun = await db.battlePass.CountAsync();
        await initializer.InitializeAsync();

        Assert.True(afterFirstRun > 0);
        Assert.Equal(afterFirstRun, await db.battlePass.CountAsync());
    }

    [Fact]
    public async Task SeededTrackHasAtMostOneFreeAndOnePaidItemPerTier()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new Database(new DbContextOptionsBuilder<Database>().UseSqlite(connection).Options);
        await new BattlePassInitializer(db).InitializeAsync();

        var items = await db.battlePass.ToListAsync();

        Assert.All(items, i => Assert.True(i.Tier >= 1));
        Assert.Equal(items.Count, items.Select(i => (i.Tier, i.IsPaid)).Distinct().Count());
    }
}
}
public class BattlePassServiceTests : IDisposable
{
    private readonly InMemoryDb mem = new();
    private readonly BattlePassRepository battlePassRepository;
    private readonly ObservationService service;
    private readonly Unlock freeGif = new() { Tier = 1, IsPaid = false, Feature = UnlockType.Gif };
    private readonly ReSkin freeReskin = new() { Tier = 2, IsPaid = false, PrimaryColor = 0x111111 };
    private readonly Unlock paidBadge1 = new() { Tier = 1, IsPaid = true, Feature = UnlockType.Badge1 };
    private readonly ReSkin paidReskin = new() { Tier = 2, IsPaid = true, PrimaryColor = 0x222222 };
    private readonly Unlock paidBadge2 = new() { Tier = 3, IsPaid = true, Feature = UnlockType.Badge2 };
    public BattlePassServiceTests()
    {
        battlePassRepository = new BattlePassRepository(mem.Db);
        service = new ObservationService(
            new ObservationRepository(mem.Db),
            new CommentRepository(mem.Db),
            new ProposalRepository(mem.Db),
            new TaxonRepository(mem.Db),
            new AuthorRepository(mem.Db),
            battlePassRepository);
    }
    public void Dispose() => mem.Dispose();
    private async Task SeedTrack()
    {
        mem.Db.battlePass.AddRange(freeGif, freeReskin, paidBadge1, paidReskin, paidBadge2);
        await mem.Db.SaveChangesAsync();
    }
    private async Task<int> CreateAuthor(int tier = 0, bool premium = false)
    {
        var author = new Author
        {
            Name = $"user_{Guid.NewGuid():N}",
            Email = $"{Guid.NewGuid():N}@test.dk",
            BattlePassTier = tier,
            BattlePassUpgraded = premium
        };
        mem.Db.users.Add(author);
        await mem.Db.SaveChangesAsync();
        return author.Id;
    }
    // EquipReskin uses ExecuteUpdate, which bypasses EF's change tracker, so always read fresh from the DB.
    private Task<Author> ReadAuthor(int id) => mem.Db.users.AsNoTracking().SingleAsync(a => a.Id == id);

    [Fact]
    public async Task RepositoryFindsItemByTierAndTrack()
    {
        await SeedTrack();

        var item = await battlePassRepository.getBattlePassItem(2, isPaid: true);

        var reskin = Assert.IsType<ReSkin>(item);
        Assert.Equal(0x222222u, reskin.PrimaryColor);
    }

    [Fact]
    public async Task RepositoryReturnsNullForEmptySlot()
    {
        await SeedTrack();

        Assert.Null(await battlePassRepository.getBattlePassItem(3, isPaid: false));
    }

    [Fact]
    public async Task DatabaseRejectsTwoItemsInSameSlot()
    {
        await SeedTrack();
        mem.Db.battlePass.Add(new Unlock { Tier = 1, IsPaid = false, Feature = UnlockType.Emote });

        await Assert.ThrowsAsync<DbUpdateException>(() => mem.Db.SaveChangesAsync());
    }

        [Fact]
    public void GetBattlePassItemsIsEmptyWithoutSeed()
    {
        Assert.Empty(service.GetBattlePassItems());
    }

    [Fact]
    public async Task GetBattlePassItemsMapsToCorrectDtoTypes()
    {
        await SeedTrack();

        var items = service.GetBattlePassItems();

        Assert.Equal(5, items.Count);
        Assert.Equal(3, items.OfType<UnlockDTO>().Count());
        Assert.Equal(2, items.OfType<ReskinDTO>().Count());
        Assert.Contains(items.OfType<UnlockDTO>(), u => u.ItemTier == 1 && !u.IsPaid && u.Feature == UnlockType.Gif);
        Assert.Contains(items.OfType<ReskinDTO>(), r => r.ItemTier == 2 && r.IsPaid && r.PrimaryColor == 0x222222u);
    }
        [Fact]
    public async Task AddXpCreatesAuthorWhenMissingAndPersistsXp()
    {
        int id = await service.AddXp(null, "newbie", "newbie@test.dk", 150);

        var author = await ReadAuthor(id);
        Assert.Equal(1, author.BattlePassTier);
        Assert.Equal(50, author.CurrentXP);
    }

    [Fact]
    public async Task AddXpAccumulatesOnExistingAuthor()
    {
        int id = await CreateAuthor();
        var email = (await ReadAuthor(id)).Email;

        await service.AddXp(id, "x", email, 50);
        await service.AddXp(id, "x", email, 50);

        var author = await ReadAuthor(id);
        Assert.Equal(1, author.BattlePassTier);
        Assert.Equal(0, author.CurrentXP); // XP resets when you level up
    }

    [Fact]
    public async Task UnlockPremiumSetsFlag()
    {
        int id = await CreateAuthor();
        var email = (await ReadAuthor(id)).Email;

        await service.UnlockPremium(id, "x", email);

        Assert.True((await ReadAuthor(id)).BattlePassUpgraded);
    }

        [Fact]
    public async Task PostingAnObservationGives50Xp()
    {
        int id = await CreateAuthor();
        var email = (await ReadAuthor(id)).Email;

        await service.AddObservation(new CreateObservationDTO("A heron", "x", email, AuthorId: id));

        Assert.Equal(50, (await ReadAuthor(id)).CurrentXP);
    }

    [Fact]
    public async Task CommentingGives10Xp()
    {
        int poster = await CreateAuthor();
        var observation = await service.AddObservation(
            new CreateObservationDTO("A heron", "p", (await ReadAuthor(poster)).Email, AuthorId: poster));
        int commenter = await CreateAuthor();

        await service.AddComment(new CreateCommentDTO(observation!.Id, "Nice!", "c", (await ReadAuthor(commenter)).Email, commenter));

        Assert.Equal(10, (await ReadAuthor(commenter)).CurrentXP);
    }

    [Fact]
    public async Task ProposingGives20Xp()
    {
        mem.Db.taxons.Add(new Taxon { TaxonId = 9001, VernacularName = "Testfugl" });
        await mem.Db.SaveChangesAsync();
        int poster = await CreateAuthor();
        var observation = await service.AddObservation(
            new CreateObservationDTO("A bird", "p", (await ReadAuthor(poster)).Email, AuthorId: poster));
        int proposer = await CreateAuthor();

        await service.AddProposal(new CreateProposalDTO(observation!.Id, 9001, "Looks like it", "q", (await ReadAuthor(proposer)).Email, proposer));

        Assert.Equal(20, (await ReadAuthor(proposer)).CurrentXP);
    }
        [Fact]
    public async Task ObservationShowsHighestUnlockedBadge()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 3, premium: true);

        var created = await service.AddObservation(new CreateObservationDTO("A heron", "x", (await ReadAuthor(id)).Email, AuthorId: id));

        Assert.Equal(UnlockType.Badge2, created!.AuthorBadge);
    }

    [Fact]
    public async Task ObservationShowsNoBadgeWithoutPremium()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 3, premium: false);

        var created = await service.AddObservation(new CreateObservationDTO("A heron", "x", (await ReadAuthor(id)).Email, AuthorId: id));

        Assert.Null(created!.AuthorBadge);
    }

    [Fact]
    public async Task GifEmbeddingRequiresTheGifUnlock()
    {
        await SeedTrack();
        int poster = await CreateAuthor();
        var observation = await service.AddObservation(
            new CreateObservationDTO("A heron", "p", (await ReadAuthor(poster)).Email, AuthorId: poster));
        int unlocked = await CreateAuthor(tier: 1);
        int locked = await CreateAuthor(tier: 0);

        var withGif = await service.AddComment(new CreateCommentDTO(observation!.Id, "a", "u", (await ReadAuthor(unlocked)).Email, unlocked));
        var withoutGif = await service.AddComment(new CreateCommentDTO(observation.Id, "b", "l", (await ReadAuthor(locked)).Email, locked));

        Assert.True(withGif!.CanEmbedGifs);
        Assert.False(withoutGif!.CanEmbedGifs);
}

    [Fact]
    public async Task EquipUnlockedFreeReskinSucceeds()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 2);

        Assert.True(await service.EquipReskin(id, freeReskin.Id));
        Assert.Equal(freeReskin.Id, (await ReadAuthor(id)).EquippedReskinId);
    }

    [Fact]
    public async Task EquipPaidReskinWithPremiumSucceeds()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 2, premium: true);

        Assert.True(await service.EquipReskin(id, paidReskin.Id));
        Assert.Equal(paidReskin.Id, (await ReadAuthor(id)).EquippedReskinId);
    }

    [Fact]
    public async Task EquipNullUnequips()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 2);
        await service.EquipReskin(id, freeReskin.Id);

        Assert.True(await service.EquipReskin(id, null));
        Assert.Null((await ReadAuthor(id)).EquippedReskinId);
    }
    
        [Fact]
    public async Task EquipReskinAboveOwnTierFails()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 1);

        Assert.False(await service.EquipReskin(id, freeReskin.Id));
        Assert.Null((await ReadAuthor(id)).EquippedReskinId);
    }

    [Fact]
    public async Task EquipPaidReskinWithoutPremiumFails()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 5, premium: false);

        Assert.False(await service.EquipReskin(id, paidReskin.Id));
        Assert.Null((await ReadAuthor(id)).EquippedReskinId);
    }

    [Fact]
    public async Task EquipNonReskinItemFails()
    {
        await SeedTrack();
        int id = await CreateAuthor(tier: 5, premium: true);

        Assert.False(await service.EquipReskin(id, freeGif.Id));
    }

    [Fact]
    public async Task EquipForUnknownAuthorFails()
    {
        await SeedTrack();

        Assert.False(await service.EquipReskin(424242, freeReskin.Id));
    }
}