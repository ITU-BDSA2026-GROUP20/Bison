namespace Bison.Core.models;
using Bison.Core.models.BattlePass;
public record ProposalDTO(
    int AuthorId,
    string AuthorName,
    string? TaxonName,
    string Text,
    string TimeStamp,
    bool CanEmbedGifs,
    UnlockType? AuthorBadge,
    int ObservationId
);