namespace Bison.Core.models;
using Bison.Core.models.BattlePass;
public record CommentDTO(
    int AuthorId,
    string AuthorName,
    string Text,
    string TimeStamp,
    bool CanEmbedGifs,
    UnlockType? AuthorBadge,
    int ObservationId
);