namespace Bison.Razor;

public static class CssColor
{
    public static string Hex(uint argb) => "#" + (argb & 0x00FFFFFF).ToString("X6");
}
