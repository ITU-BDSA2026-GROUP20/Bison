using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.models;

namespace Bison.Razor.Pages;

public class PublicModel : PageModel
{
    private readonly IObservationService service;
    required public List<ObservationDTO> Observations { get; set; }
    public List<TaxonDTO>? UniTaxons { get; set; }
    
    [BindProperty(SupportsGet = true, Name = "taxon")]
    public int? TaxonFilter { get; set; }

    public int PageNum { get; private set; }

    public PublicModel(IObservationService ser)
    {
        service = ser;
    }

    public ActionResult OnGet([FromQuery(Name = "page")] int? page)
    {
        PageNum = Math.Max(page ?? 1, 1);
        var all = service.GetAllObservations();
        UniTaxons = service.GetUniqueTaxons();

        if (TaxonFilter is int id)
        {
            var root = service.GetTaxon(TaxonFilter.Value);
            if (root is null)
                return Redirect("/");

            var raw = service.GetObservationEntities();
            
            var entities = service.GetObservationEntities().Where(e => e.Taxon is not null).ToArray();

            var seq = Dafny.Sequence<Observation>.FromArray(entities);
            var kept = Bison.Core.dafny.Taxonomy.__default.FilterByTaxon(root, seq).CloneAsArray().Select(o => o.Id).ToHashSet();

            Observations = all.Where(d => kept.Contains(d.Id)).ToList();
        }
        else 
            Observations = service.GetObservations(page: PageNum);

        return Page();
    }
}
