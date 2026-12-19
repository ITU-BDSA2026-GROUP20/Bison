using System.Text.RegularExpressions;

namespace Bison.Core.utils;

public static class PublicUsername
{
    public static bool IsValid(string? name)
    {
        return name is not null
            && Regex.IsMatch(name, @"\A[A-Za-z0-9 _-]{3,30}\z")
            && !name.StartsWith("Guest_", StringComparison.OrdinalIgnoreCase);
    }

    public static string GenerateTemporary()
    {
        return "Guest_" + Guid.NewGuid().ToString("N")[..12];
    }
}