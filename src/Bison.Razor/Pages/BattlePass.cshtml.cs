using Bison.Core.models;
using Bison.Core.models.BattlePass;
using Bison.Core.Repositories;
using Bison.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Razor.Pages;

public class BattlePassModel : PageModel
{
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

    public int? CurrentTier => author?.BattlePassTier;

    public int? CurrentXp => author?.CurrentXP;

    public int? EquippedReskinId => author?.EquippedReskinId;

    public bool IsUnlocked(BattlePassItemDTO item) => author?.HasUnlocked(item.ItemTier, item.IsPaid) ?? false;

    private async Task<int?> GetAuthorId() => (await userManager.GetUserAsync(User))?.AuthorId;
}
