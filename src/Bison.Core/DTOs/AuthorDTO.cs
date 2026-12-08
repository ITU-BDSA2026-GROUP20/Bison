namespace Bison.Core.models;
using Bison.Core.models.BattlePass;
public record AuthorDTO(
    int Id,
    string Name,
    string Email,
    int BattlePassTier,
    bool BattlePassUpgraded,
    int CurrentXP,
    int? EquippedReskinId,
    ReSkin? EquippedReskin
);