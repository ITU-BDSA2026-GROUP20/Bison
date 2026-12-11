using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.models;
using Bison.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using System.Text;

namespace Bison.Razor.Pages;

[Authorize]
public class UserInformationModel : PageModel
{
    private readonly IObservationService service;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;
    required public ApplicationUser? user { get; set; }
    required public Author? Author { get; set; }
    required public List<ObservationDTO> Observations { get; set; }
    required public List<CommentDTO> Comments { get; set; }
    required public List<ProposalDTO> Proposals { get; set; }
    
    [BindProperty]
    public bool? KeepObservations { get; set; }
    public UserInformationModel(IObservationService ser, UserManager<ApplicationUser> usrMgr, SignInManager<ApplicationUser> signInMgr)
    {
        service = ser;
        userManager = usrMgr;
        signInManager = signInMgr;
    }
    
    public async Task<ApplicationUser?> LoadAsync()
    {
        user = await userManager.GetUserAsync(User);
        if (user is null)
            return null;

        if (user.AuthorId is int authorId)
        {
            Author = service.GetAuthor(authorId);
            Observations = service.GetAllAuthorObservations(authorId);
            Comments = service.GetAuthorComments(authorId);
            Proposals = service.GetAuthorProposals(authorId);
        }
        return user;
    }
    
    public async Task<IActionResult> OnGetAsync()
    {
        if (await LoadAsync() is null) return Challenge();
        return Page();
    }

    public async Task<IActionResult> OnGetDownloadAsync()
    {
        var user = await LoadAsync();
        if (user is null) return Challenge();

        var logins = await userManager.GetLoginsAsync(user);
        var sb = new StringBuilder();

        sb.AppendLine("=== ACCOUNT ===");
        sb.AppendLine($"UserName: {user.UserName}");
        sb.AppendLine($"Email: {user.Email}");

        if (Author is not null)
        {
            sb.AppendLine();
            sb.AppendLine("=== AUTHOR ===");
            sb.AppendLine($"Author ID: {Author.Id}");
            sb.AppendLine($"Name: {Author.Name}");
            sb.AppendLine($"Email: {Author.Email}");
            sb.AppendLine($"Battle pass tier: {Author.BattlePassTier}");
            sb.AppendLine($"Battle pass upgraded: {Author.BattlePassUpgraded}");
            sb.AppendLine($"Current XP: {Author.CurrentXP}");
            sb.AppendLine($"Equipped Reskin Primary Color Code: {Author.EquippedReskin?.PrimaryColor ?? null}");
            sb.AppendLine($"Equipped Reskin Secondary Color Code: {Author.EquippedReskin?.SecondaryColor ?? null}");
            sb.AppendLine($"Equipped Reskin Background Color Code: {Author.EquippedReskin?.BackgroundColor ?? null}");
            sb.AppendLine($"Equipped Reskin Text Color Code: {Author.EquippedReskin?.TextColor ?? null}");

            sb.AppendLine();
            sb.AppendLine($"=== OBSERVATIONS ({Observations.Count}) ===");
            foreach (var o in Observations)
            {
                sb.AppendLine($"[{o.TimeStamp:yyyy-MM-dd HH:mm}] #{o.Id}");
                sb.AppendLine($"  Text: {o.Text}");
                sb.AppendLine($"  Taxon: {o.TaxonName ?? "Unknown"}");
                if (o.PhotoName is not null) sb.AppendLine($"  Photo: {o.PhotoName}");
                sb.AppendLine();
            }

            sb.AppendLine($"=== COMMENTS ({Comments.Count}) ===");
            foreach (var c in Comments)
                sb.AppendLine($"[{c.TimeStamp:yyyy-MM-dd HH:mm}] {c.Text}");

            sb.AppendLine();
            sb.AppendLine($"=== PROPOSALS ({Proposals.Count}) ===");
            foreach (var p in Proposals)
                sb.AppendLine($"[{p.TimeStamp:yyyy-MM-dd HH:mm}] Proposed {p.TaxonName}: {p.Text}");
        }

        var bytes = new UTF8Encoding(false).GetBytes(sb.ToString());
        return File(bytes, "text/plain; charset=utf-8", "bison-my-data.txt");
    }
    public async Task<IActionResult> OnPostForgetMeAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (KeepObservations is null)
        {
            ModelState.AddModelError(nameof(KeepObservations), "Choose whether to keep your observations online.");
            await LoadAsync();
            return Page();
        }

        if (user.AuthorId is int authorId)
        {
            var deletedPhotos = await service.ForgetAuthor(authorId, KeepObservations.Value);
            foreach (var photo in deletedPhotos)
            {
                // GetFileName makes sure we only ever delete inside the uploads folder
                var path = Path.Combine("wwwroot", "uploads", Path.GetFileName(photo));
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Could not delete your account. Please try again.");
            await LoadAsync();
            return Page();
        }
        
        await signInManager.SignOutAsync();
        return Redirect("/");
    }
}