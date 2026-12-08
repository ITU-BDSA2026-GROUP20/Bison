using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.models;
using Bison.Infrastructure;
using Microsoft.AspNetCore.Authorization;

namespace Bison.Razor.Pages;

[Authorize]
public class UserInformationModel : PageModel
{
    private readonly IObservationService service;
    private readonly UserManager<ApplicationUser> userManager;
    required public Author author { get; set; }
    required public List<ObservationDTO> observations { get; set; }
    required public List<CommentDTO> comments { get; set; }
    required public List<ProposalDTO> proposals { get; set; }

    public UserInformationModel(IObservationService ser, UserManager<ApplicationUser> usrMgr)
    {
        service = ser;
        userManager = usrMgr;
    }
    
    public async Task<ActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null || user.AuthorId is not int authorId)
            return Challenge();

        author = service.GetAuthor(authorId);
        observations = service.GetObservations(authorId);
        comments = service.GetComments(author);
        proposals = service.GetProposals(author);

        return Page();
    }
}