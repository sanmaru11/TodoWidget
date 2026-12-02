namespace TodoWidget.Core;

public readonly record struct PaletteColor(string Name, string Bg, string Mid, string Ink);

public static class Palette
{
    static readonly Dictionary<string, PaletteColor> Colors = new()
    {
        ["peach"] = new("복숭아", "#FFD6C4", "#F08A5D", "#9A4A26"),
        ["lilac"] = new("라일락", "#DDD3FF", "#8A6FE8", "#5338B0"),
        ["pink"] = new("분홍", "#FFD3E6", "#E8609A", "#A1265A"),
        ["sky"] = new("하늘", "#C4ECF7", "#3AAFD6", "#1A6F8C"),
        ["butter"] = new("버터", "#FFEFA6", "#E8B21A", "#7D5C00"),
        ["mint"] = new("민트", "#C6F0DC", "#3FB98A", "#1E7656"),
        ["default"] = new("기본", "#ECE6F0", "#9A8AAE", "#5E5070"),
    };

    public static IReadOnlyList<string> Keys { get; } = Colors.Keys.ToList();

    /// <summary>모르는 키는 기본 색으로.</summary>
    public static PaletteColor Get(string key) =>
        Colors.TryGetValue(key, out var c) ? c : Colors["default"];
}
