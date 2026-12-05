namespace Bison.Core.models;
using Bison.Core.models.BattlePass;
public record ObservationDTO(
    int Id,
    string Text,
    int AuthorId,
    string AuthorName,
    string TimeStamp,
    int? TaxonId,
    string? TaxonName,
    string? PhotoName,
    UnlockType? AuthorBadge,
    PhotoLicense? License = null
);