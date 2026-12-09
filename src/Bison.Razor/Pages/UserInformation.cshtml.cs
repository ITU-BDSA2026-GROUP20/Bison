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
    required public Author? Author { get; set; }
    required public List<ObservationDTO> Observations { get; set; }
    required public List<CommentDTO> Comments { get; set; }
    required public List<ProposalDTO> Proposals { get; set; }

    public UserInformationModel(IObservationService ser, UserManager<ApplicationUser> usrMgr)
    {
        service = ser;
        userManager = usrMgr;
    }
    
    public async Task<ActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (user.AuthorId is int authorId)
        {
            Author = service.GetAuthor(authorId);
            Observations = service.GetObservations(authorId);
            Comments = service.GetComments(Author);
            Proposals = service.GetProposals(Author);
        }

        return Page();
    }
}