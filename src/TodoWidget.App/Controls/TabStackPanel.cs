using System.Windows;
using System.Windows.Controls;

namespace TodoWidget.App.Controls;

/// <summary>
/// 탭들이 주어진 높이를 나눠 갖되 하나가 MaxTabHeight를 넘지 않게 위에서부터 쌓는다.
/// (UniformGrid는 탭이 적을 때 칸이 벌어져서 쓰지 않는다)
/// </summary>
public class TabStackPanel : Panel
{
    public double Gap { get; set; } = 8;
    public double MaxTabHeight { get; set; } = 150;
    /// <summary>탭의 그림자가 칸 경계에서 잘리지 않도록 양옆으로 내주는 여유(가운데 정렬은 그대로).</summary>
    public double Overhang { get; set; } = 8;

    double SlotHeight(double available, int count)
    {
        if (count == 0) return 0;
        if (double.IsInfinity(available)) return MaxTabHeight;
        return Math.Min(MaxTabHeight, Math.Max(0, (available - (count - 1) * Gap) / count));
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var n = InternalChildren.Count;
        var h = SlotHeight(availableSize.Height, n);
        foreach (UIElement child in InternalChildren) child.Measure(new Size(availableSize.Width + 2 * Overhang, h));
        return new Size(availableSize.Width, n == 0 ? 0 : n * h + (n - 1) * Gap);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var n = InternalChildren.Count;
        var h = SlotHeight(finalSize.Height, n);
        double y = 0;
        foreach (UIElement child in InternalChildren)
        {
            child.Arrange(new Rect(-Overhang, y, finalSize.Width + 2 * Overhang, h));
            y += h + Gap;
        }
        return finalSize;
    }
}
