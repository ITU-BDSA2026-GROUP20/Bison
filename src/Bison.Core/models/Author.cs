namespace Bison.Core.models;
using System.Text.Json.Serialization;
using Bison.Core.models.BattlePass;
public class Author
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int BattlePassTier { get; set; } = 0;
    public bool BattlePassUpgraded { get; set; } = false;
    public int CurrentXP { get; set; } = 0;
    public int? EquippedReskinId { get; set; }
    public ReSkin? EquippedReskin { get; set; }
    [JsonIgnore] // Is needed so public timeline filter doesn't try to set Posts
    public List<Post> Posts { get; set; } = new();

    public const int XpPerTier = 100;
    public const string DeletedAuthorName = "deleted author";
    public bool HasUnlocked(int tier, bool isPaid) => tier <= BattlePassTier && (!isPaid || BattlePassUpgraded);

    public void AddXp(int amount)
    {
        CurrentXP += amount;
        BattlePassTier += CurrentXP / XpPerTier;
        CurrentXP %= XpPerTier;
    }
}