using Bison.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Razor.Pages;

[Authorize]
public class UsernameModel(
    IObservationService service,
    UserManager<ApplicationUser> userManager) : PageModel
{
    [BindProperty]
    public string Username { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (user.AuthorId is int authorId)
            Username = service.GetAuthor(authorId).Name;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
            return Page();

        var error = await service.SetPublicUsername(user.Id, Username);

        if (error is not null)
        {
            ModelState.AddModelError(nameof(Username), error);
            return Page();
        }

        return RedirectToPage("/UserInformation");
    }
}