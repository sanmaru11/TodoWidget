using System.Windows.Media;

namespace TodoWidget.App.ViewModels;

/// <summary>"#RRGGBB" → 고정(Frozen) 브러시. 같은 색은 하나만 만든다.</summary>
public static class BrushCache
{
    static readonly Dictionary<string, SolidColorBrush> Cache = new();

    public static SolidColorBrush Get(string hex)
    {
        if (!Cache.TryGetValue(hex, out var b))
        {
            b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            Cache[hex] = b;
        }
        return b;
    }
}
