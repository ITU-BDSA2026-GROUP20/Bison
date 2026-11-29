using Bison.Core.models.BattlePass;
using Bison.Core.Repositories;
using Bison.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Razor.Pages;

public class BattlePassModel : PageModel
{
    private readonly IObservationService service;
    private readonly UserManager<ApplicationUser> userManager;
    private int tier;
    private bool upgraded;

    public BattlePassModel(IObservationService service, UserManager<ApplicationUser> userManager)
    {
        this.service = service;
        this.userManager = userManager;
    }

    public IReadOnlyList<BattlePassItemDTO> Items { get; private set; } = Array.Empty<BattlePassItemDTO>();

    public async Task OnGetAsync()
    {
        Items = service.GetBattlePassItems();

        var authorId = (await userManager.GetUserAsync(User))?.AuthorId;
        if (authorId is not int id) return;

        tier = service.GetBattlePassTier(id);
        upgraded = service.HasUpgradedBattlePass(id);
    }

    public bool IsUnlocked(BattlePassItemDTO item) => item.ItemTier <= tier && (!item.IsPaid || upgraded);
}
