using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace Bison.PlaywrightTests;

[TestFixture]
public class BattlePassTests : PageTest
{
    private BisonServer server = null!;

    [OneTimeSetUp]
    public async Task StartBison() => server = await BisonServer.StartAsync();

    [OneTimeTearDown]
    public async Task StopBison()
    {
        if (server is not null) await server.DisposeAsync();
    }

    // Registers a new user, so that every test starts at tier 0 with no premium.
    private async Task Login()
    {
        string email = $"bp-{Guid.NewGuid():N}@test.dk";
        await Page.GotoAsync($"{server.BaseUrl}/Identity/Account/Register");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync("Test1234!");
        await Page.GetByLabel("Confirm Password").FillAsync("Test1234!");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Register", Exact = true }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Logout" })).ToBeVisibleAsync();
    }

    private async Task GotoBattlePass() => await Page.GotoAsync($"{server.BaseUrl}/BattlePass");

    private ILocator AddXpButton => Page.GetByRole(AriaRole.Button, new() { Name = "Add 50 XP" });

    private int xpClicks;
    private async Task AddXp(int clicks)
    {
        for (int i = 0; i < clicks; i++)
        {
            await AddXpButton.ClickAsync();
            xpClicks++;
            int total = xpClicks * 50;
            await Expect(Page.GetByText($"Tier {total / 100}: {total % 100} / 100 XP")).ToBeVisibleAsync();
        }
    }

    [SetUp]
    public void ResetXpCounter() => xpClicks = 0;
    private ILocator FirstFreeReskin => Page.Locator(".cell--free.cell--reskin").First;
    private ILocator FirstPaidReskin => Page.Locator(".cell--paid.cell--reskin").First;

    [Test]
    public async Task BattlePassLinkVisibleWhenLoggedIn()
    {
        await Login();
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Battle Pass" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task TrackIsVisibleButActionsHiddenWhenLoggedOut()
    {
        await GotoBattlePass();

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Bison Battle Pass" })).ToBeVisibleAsync();
        await Expect(Page.Locator(".tier").First).ToBeVisibleAsync();
        await Expect(AddXpButton).ToBeHiddenAsync();
    }
    
        [Test]
    public async Task AddingXpFillsTheBarAndLevelsUp()
    {
        await Login();
        await GotoBattlePass();

        await Expect(Page.GetByText("/ 100 XP")).ToBeHiddenAsync();

        await AddXpButton.ClickAsync();
        await Expect(Page.GetByText("Tier 0: 50 / 100 XP")).ToBeVisibleAsync();

        await AddXpButton.ClickAsync();
        await Expect(Page.GetByText("Tier 1: 0 / 100 XP")).ToBeVisibleAsync();
    }

        [Test]
    public async Task UnlockPremiumDisablesTheButton()
    {
        await Login();
        await GotoBattlePass();

        await Page.GetByRole(AriaRole.Button, new() { Name = "Unlock premium" }).ClickAsync();

        var unlocked = Page.GetByRole(AriaRole.Button, new() { Name = "Premium unlocked" });
        await Expect(unlocked).ToBeVisibleAsync();
        await Expect(unlocked).ToBeDisabledAsync();
    }

        [Test]
    public async Task ReskinsAreLockedForNewUser()
    {
        await Login();
        await GotoBattlePass();

        await Expect(FirstFreeReskin).ToBeDisabledAsync();
        await Expect(FirstPaidReskin).ToBeDisabledAsync();
    }

    [Test]
    public async Task ReachingTier2UnlocksFreeButNotPaidReskin()
    {
        await Login();
        await GotoBattlePass();

        await AddXp(4);
        await Expect(FirstFreeReskin).ToBeEnabledAsync();
        await Expect(FirstPaidReskin).ToBeDisabledAsync();
    }

    [Test]
    public async Task PremiumUnlocksPaidReskinAtSameTier()
    {
        await Login();
        await GotoBattlePass();

        await AddXp(4);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Unlock premium" }).ClickAsync();

        await Expect(FirstPaidReskin).ToBeEnabledAsync();
    }

        [Test]
    public async Task EquippedReskinIsSavedAcrossReloads()
    {
        await Login();
        await GotoBattlePass();
        await AddXp(4);
        
        var response = await Page.RunAndWaitForResponseAsync(
            () => FirstFreeReskin.ClickAsync(),
            r => r.Url.Contains("handler=Equip"));
        Assert.That(response.Status, Is.EqualTo(204));
        await Expect(FirstFreeReskin).ToHaveAttributeAsync("aria-pressed", "true");

        await Page.ReloadAsync();

        await Expect(FirstFreeReskin).ToHaveAttributeAsync("aria-pressed", "true");
    }

    [Test]
    public async Task ClickingEquippedReskinAgainUnequipsIt()
    {
        await Login();
        await GotoBattlePass();
        await AddXp(4);
        await Page.RunAndWaitForResponseAsync(() => FirstFreeReskin.ClickAsync(), r => r.Url.Contains("handler=Equip"));

        await Page.RunAndWaitForResponseAsync(() => FirstFreeReskin.ClickAsync(), r => r.Url.Contains("handler=Equip"));
        await Page.ReloadAsync();

        await Expect(FirstFreeReskin).ToHaveAttributeAsync("aria-pressed", "false");
    }
}