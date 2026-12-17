using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.models;

namespace Bison.Razor.Pages;

public class AuthorTimelineModel : PageModel
{
    private readonly IObservationService service;
    required public List<ObservationDTO> Observations { get; set; }
    public int AuthorId { get; private set; }
    public string AuthorName { get; private set; } = "";
    public int PageNum { get; private set; }

    public AuthorTimelineModel(IObservationService ser)
    {
        service = ser;
    }

    public ActionResult OnGet(int? userId, [FromQuery] int? page)
    {
        if (page is null or < 1)
            return Redirect(userId is null ? "/obs?page=1" : $"/obs/{userId}?page=1");

        Observations = userId is null
            ? service.GetObservations(page)
            : service.GetObservations(userId.Value, page);
        AuthorId = userId ?? 0;
        AuthorName = userId is int id
            ? service.GetAuthor(id).Name
            : "All";

        if (string.IsNullOrWhiteSpace(AuthorName))
            AuthorName = $"Author {userId}";
        PageNum = page.Value;
        return Page();
    }

}

