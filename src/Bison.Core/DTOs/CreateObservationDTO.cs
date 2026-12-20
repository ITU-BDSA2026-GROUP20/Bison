namespace Bison.Core.models;

public record CreateObservationDTO(
    string Text,
    string AuthorName,
    string AuthorEmail,
    int? TaxonId = null,
    int? AuthorId = null,
    string? PhotoName = null,
    PhotoLicense? License = null
);
