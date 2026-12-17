using Microsoft.Playwright.NUnit;
using Microsoft.Playwright;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Bison.Core.models;

namespace Bison.PlaywrightTests;

[TestFixture]
public class EndToEndTests : PageTest
{
    private BisonServer server = null!;

    [OneTimeSetUp]
    public async Task StartServer() => server = await BisonServer.StartAsync();

    [OneTimeTearDown]
    public async Task StopServer() => await server.DisposeAsync();
    private async Task<string> RegisterNewUserAsync()
    {
        string email = $"e2e-{Guid.NewGuid():N}@test.dk";
        const string password = "Test1234!";

        await Page.GotoAsync($"{server.BaseUrl}/Identity/Account/Register");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await Page.GetByLabel("Confirm Password").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register", Exact = true }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Logout" })).ToBeVisibleAsync();
        return email;
    }
    private async Task<int> PostObservationAsync(string text, string? taxon = null)
    {
        await Page.GotoAsync($"{server.BaseUrl}/new");
        await Page.Locator("#Text").FillAsync(text);
        if (taxon is not null)
            await Page.Locator("#TaxonId").SelectOptionAsync(new SelectOptionValue { Label = taxon });
        await Page.GetByRole(AriaRole.Button, new() { Name = "Post observation" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(@"/ob/\d+$"));
        return int.Parse(Page.Url.Split('/').Last());
    }
    private async Task ForgetMeAsync(bool keepObservations)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = "about me" }).ClickAsync();
        await Page.Locator("summary", new() { HasText = "Forget me" }).ClickAsync();
        await Page.GetByLabel(keepObservations ? "Yes, keep my observations on the site" : "No, delete my observations").CheckAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Delete my data and log out" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Login" })).ToBeVisibleAsync();
    }
    private async Task AssertNoAccessibilityProblemsAsync()
    {
        AxeResult result = await Page.RunAxe();

        var problems = result.Violations.Select(v =>
            $"{v.Id} ({v.Impact}): {v.Help}\n    on: {string.Join("\n        ", v.Nodes.Select(n => n.Html))}");

        Assert.That(problems, Is.Empty, $"Axe found accessibility problems on {Page.Url}");
    }

    [Test]
    public async Task PostedObservationIsStoredInTheDatabaseForTheLoggedInAuthor()
    {
        // Arrange
        string email = await RegisterNewUserAsync();
        string text = $"Grey heron at Utterslev Mose {Guid.NewGuid():N}";

        // Act
        int id = await PostObservationAsync(text, taxon: "Fiskehejre");

        // Assert
        using var db = server.OpenDatabase();
        var stored = await db.readings.AsNoTracking()
            .Include(o => o.Author)
            .Include(o => o.Taxon)
            .SingleAsync(o => o.Id == id);

        Assert.That(stored.Text, Is.EqualTo(text));
        Assert.That(stored.Author.Email, Is.EqualTo(email));
        Assert.That(stored.Taxon?.VernacularName, Is.EqualTo("Fiskehejre"));

        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Email == email);
        Assert.That(user.AuthorId, Is.EqualTo(stored.AuthorId));
    }

    [Test]
    public async Task ObservationsAreStoredForTheirOwnAuthor()
    {
        string sean = await RegisterNewUserAsync();
        await PostObservationAsync("Sean saw a spoonbill");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Logout" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Login" })).ToBeVisibleAsync();

        string mikkel = await RegisterNewUserAsync();
        await PostObservationAsync("Mikkel saw a cormorant");

        using var db = server.OpenDatabase();
        var seanTexts = await db.readings.Where(o => o.Author.Email == sean).Select(o => o.Text).ToListAsync();
        var mikkelTexts = await db.readings.Where(o => o.Author.Email == mikkel).Select(o => o.Text).ToListAsync();

        Assert.That(seanTexts, Is.EqualTo(new[] { "Sean saw a spoonbill" }));
        Assert.That(mikkelTexts, Is.EqualTo(new[] { "Mikkel saw a cormorant" }));
    }

    [Test]
    public async Task PostedObservationIsShownOnItsPageAndInMyObservations()
    {
        await RegisterNewUserAsync();
        string text = $"Little egret in the harbour {Guid.NewGuid():N}";

        await PostObservationAsync(text);
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();

        await Page.GetByRole(AriaRole.Link, new() { Name = "My Observations" }).ClickAsync();
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
    }

    [Test]
    public async Task ChangingUsernameUpdatesExistingObservation()
    {
        await RegisterNewUserAsync();
        int id = await PostObservationAsync("A heron near the lake");

        string username = $"Bird_{Guid.NewGuid():N}"[..20];

        await Page.GetByRole(AriaRole.Link, new() { Name = "about me" }).ClickAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Change public username" }).ClickAsync();

        await Page.GetByLabel("Username").FillAsync(username);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save username" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{server.BaseUrl}/UserInformation");

        await Page.GotoAsync($"{server.BaseUrl}/ob/{id}");

        await Expect(Page.GetByRole(AriaRole.Link, new()
        {
            Name = username,
            Exact = true
        })).ToBeVisibleAsync();
    }

    [Test]
    public async Task DuplicatePublicUsernameIsRejectedRegardlessOfCase()
    {
        string username = $"Bird_{Guid.NewGuid():N}"[..20];

        await RegisterNewUserAsync();
        await Page.GotoAsync($"{server.BaseUrl}/Username");

        await Page.GetByLabel("Username").FillAsync(username);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save username" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{server.BaseUrl}/UserInformation");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Logout" }).ClickAsync();

        await RegisterNewUserAsync();
        await Page.GotoAsync($"{server.BaseUrl}/Username");

        await Page.GetByLabel("Username").FillAsync(username.ToLowerInvariant());
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save username" }).ClickAsync();

        await Expect(Page.GetByText("Username is already taken.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task FirstObservationUsesTemporaryUsernameInsteadOfEmail()
    {
        string email = await RegisterNewUserAsync();
        int id = await PostObservationAsync("A bird near the lake");

        using var db = server.OpenDatabase();

        var observation = await db.readings
            .Include(o => o.Author)
            .SingleAsync(o => o.Id == id);

        Assert.That(observation.Author.Name,
            Does.Match(@"^Guest_[0-9a-f]{12}$"));

        await Expect(Page.GetByRole(AriaRole.Link, new()
        {
            Name = observation.Author.Name,
            Exact = true
        })).ToBeVisibleAsync();

        Assert.That(await Page.Locator("body").InnerTextAsync(),
            Does.Not.Contain(email));
    }

    [Test]
    public async Task EmptyObservationIsNotStored()
    {
        string email = await RegisterNewUserAsync();

        await Page.GotoAsync($"{server.BaseUrl}/new");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Post observation" }).ClickAsync();

        await Expect(Page.GetByText("The Text field is required.")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync($"{server.BaseUrl}/new");

        using var db = server.OpenDatabase();
        Assert.That(await db.readings.CountAsync(o => o.Author.Email == email), Is.Zero);
        Assert.That(await db.users.AnyAsync(a => a.Email == email), Is.False);
    }

    [Test]
    public async Task CommentIsStoredOnTheObservationForTheAuthor()
    {
        string email = await RegisterNewUserAsync();
        string text = $"Nice find! {Guid.NewGuid():N}";

        await Page.GotoAsync($"{server.BaseUrl}/ob/1");
        await Page.Locator("#CommentText").FillAsync(text);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Comment", Exact = true }).ClickAsync();
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();

        using var db = server.OpenDatabase();
        var comment = await db.comments.AsNoTracking()
            .Include(c => c.Author)
            .SingleAsync(c => c.Text == text);

        Assert.That(comment.ObservationId, Is.EqualTo(1));
        Assert.That(comment.Author.Email, Is.EqualTo(email));
    }

    [Test]
    public async Task ProposalIsStoredOnTheObservationForTheAuthor()
    {
        string email = await RegisterNewUserAsync();
        string reason = $"Looks too big for a grey heron {Guid.NewGuid():N}";

        await Page.GotoAsync($"{server.BaseUrl}/ob/1");
        await Page.Locator("#ProposalTaxonId").SelectOptionAsync(new SelectOptionValue { Label = "Sølvhejre" });
        await Page.Locator("#ProposalText").FillAsync(reason);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Propose", Exact = true }).ClickAsync();
        await Expect(Page.GetByText(reason)).ToBeVisibleAsync();

        using var db = server.OpenDatabase();
        var proposal = await db.proposals.AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Taxon)
            .SingleAsync(p => p.Text == reason);

        Assert.That(proposal.ObservationId, Is.EqualTo(1));
        Assert.That(proposal.Author.Email, Is.EqualTo(email));
        Assert.That(proposal.Taxon.VernacularName, Is.EqualTo("Sølvhejre"));
    }

    [Test]
    public async Task PublicTimelineHasNoAccessibilityProblems()
    {
        await Page.GotoAsync(server.BaseUrl);
        await AssertNoAccessibilityProblemsAsync();
    }
    [Test]
    public async Task NewObservationPageHasNoAccessibilityProblems()
    {
        await RegisterNewUserAsync();
        await Page.GotoAsync($"{server.BaseUrl}/new");
        await AssertNoAccessibilityProblemsAsync();
    }

    [Test]
    public async Task ObservationDetailsPageHasNoAccessibilityProblems()
    {
        await RegisterNewUserAsync();
        await Page.GotoAsync($"{server.BaseUrl}/ob/1");
        await AssertNoAccessibilityProblemsAsync();
    }

    [Test]
    public async Task LoginPageHasNoAccessibilityProblems()
    {
        await Page.GotoAsync($"{server.BaseUrl}/Identity/Account/Login");
        await AssertNoAccessibilityProblemsAsync();
    }

    [Test]
    public async Task ForgetMeKeepingObservationsShowsThemAsDeletedUser()
    {
        string email = await RegisterNewUserAsync();
        string text = $"Kingfisher by the lake {Guid.NewGuid():N}";
        int id = await PostObservationAsync(text);

        await ForgetMeAsync(keepObservations: true);

        using (var db = server.OpenDatabase())
        {
            var kept = await db.readings.AsNoTracking().Include(o => o.Author).SingleAsync(o => o.Id == id);
            Assert.That(kept.Author.Name, Is.EqualTo(Author.DeletedAuthorName));
            Assert.That(await db.Users.AnyAsync(u => u.Email == email), Is.False);
            Assert.That(await db.users.AnyAsync(a => a.Email == email), Is.False);
        }

        await Page.GotoAsync($"{server.BaseUrl}/ob/{id}");
        await Expect(Page.GetByText(text)).ToBeVisibleAsync();
        await Expect(Page.GetByText(Author.DeletedAuthorName)).ToBeVisibleAsync();
    }

    [Test]
    public async Task ForgetMeWithoutKeepingDeletesObservationsAndComments()
    {
        string email = await RegisterNewUserAsync();
        int id = await PostObservationAsync($"Barn owl at night {Guid.NewGuid():N}");
        string comment = $"Great photo! {Guid.NewGuid():N}";
        await Page.GotoAsync($"{server.BaseUrl}/ob/1");
        await Page.Locator("#CommentText").FillAsync(comment);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Comment", Exact = true }).ClickAsync();
        await Expect(Page.GetByText(comment)).ToBeVisibleAsync();

        await ForgetMeAsync(keepObservations: false);

        using var db = server.OpenDatabase();
        Assert.That(await db.readings.AnyAsync(o => o.Id == id), Is.False);
        Assert.That(await db.comments.AnyAsync(c => c.Text == comment), Is.False);
        Assert.That(await db.Users.AnyAsync(u => u.Email == email), Is.False);
        Assert.That(await db.users.AnyAsync(a => a.Email == email), Is.False);
    }

    [Test]
    public async Task ForgetMeDoesNothingUntilUserChooses()
    {
        string email = await RegisterNewUserAsync();

        await Page.GetByRole(AriaRole.Link, new() { Name = "about me" }).ClickAsync();
        await Page.Locator("summary", new() { HasText = "Forget me" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Delete my data and log out" }).ClickAsync();

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Logout" })).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/UserInformation"));

        using var db = server.OpenDatabase();
        Assert.That(await db.Users.AnyAsync(u => u.Email == email), Is.True);
    }

    [Test]
    public async Task ForgetMeWorksForUserWhoNeverPosted()
    {
        string email = await RegisterNewUserAsync();

        await ForgetMeAsync(keepObservations: true);

        using var db = server.OpenDatabase();
        Assert.That(await db.Users.AnyAsync(u => u.Email == email), Is.False);
    }
}