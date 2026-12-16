using Bison.Core.models;
using Bison.Core.utils;
using Bison.Core.models.BattlePass;
using Bison.Core.Repositories;
using Bison.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Razor.Pages;

public class BattlePassModel : PageModel
{
    private const int XpPerClick = 50;

    private readonly IObservationService service;
    private readonly UserManager<ApplicationUser> userManager;
    private Author? author;

    public BattlePassModel(IObservationService service, UserManager<ApplicationUser> userManager)
    {
        this.service = service;
        this.userManager = userManager;
    }

    public IReadOnlyList<BattlePassItemDTO> Items { get; private set; } = Array.Empty<BattlePassItemDTO>();

    public async Task OnGetAsync()
    {
        Items = service.GetBattlePassItems();
        if (await GetAuthorId() is int id)
            author = service.GetAuthor(id);
    }

    public async Task<IActionResult> OnPostEquipAsync(int? reskinId)
    {
        if (await GetAuthorId() is not int id) return Unauthorized();
        return await service.EquipReskin(id, reskinId) ? new NoContentResult() : BadRequest();
    }

    public Task<IActionResult> OnPostAddXpAsync() =>
        UpdateAuthor((id, name, email) => service.AddXp(id, name, email, XpPerClick));

    public Task<IActionResult> OnPostUnlockPremiumAsync() => UpdateAuthor(service.UnlockPremium);

    private async Task<IActionResult> UpdateAuthor(Func<int?, string, string, Task<int>> update)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var authorId = await update(
            user.AuthorId,
            PublicUsername.GenerateTemporary(),
            user.Email ?? user.UserName ?? user.Id);

        if (user.AuthorId != authorId)
        {
            user.AuthorId = authorId;
            await userManager.UpdateAsync(user);
        }

        return RedirectToPage();
    }

    public bool IsPremium => author?.BattlePassUpgraded ?? false;

    public int? CurrentTier => author?.BattlePassTier;

    public int? CurrentXp => author?.CurrentXP;

    public int? EquippedReskinId => author?.EquippedReskinId;

    public bool IsUnlocked(BattlePassItemDTO item) => author?.HasUnlocked(item.ItemTier, item.IsPaid) ?? false;

    private async Task<int?> GetAuthorId() => (await userManager.GetUserAsync(User))?.AuthorId;
}
