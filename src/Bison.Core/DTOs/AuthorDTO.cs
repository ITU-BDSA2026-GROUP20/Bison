namespace Bison.Core.models;
public record AuthorDTO(
    int Id,
    string Name,
    string Email,
    int BattlePassTier,
    bool BattlePassUpgraded,
    int CurrentXP,
    bool? EquippedReskin
);