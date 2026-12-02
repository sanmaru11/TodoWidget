using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace TodoWidget.App.Controls;

/// <summary>
/// 글자를 세워서 위에서 아래로 쌓는 세로쓰기. 높이가 모자라면 마지막에 "⋮"로 줄인다.
/// 한글이 눕지 않게 하려고 TextBlock 회전 대신 글자별로 그린다.
/// </summary>
public class VerticalText : FrameworkElement
{
    const double Size = 12;
    const double Step = Size * 1.15;

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(VerticalText),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = DependencyProperty.Register(
        nameof(Foreground), typeof(Brush), typeof(VerticalText),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    static double StepOf(char c) => c == ' ' ? Step * 0.5 : Step;

    protected override Size MeasureOverride(Size availableSize)
    {
        var full = (Text ?? "").Sum(StepOf);
        var h = double.IsInfinity(availableSize.Height) ? full : Math.Min(full, availableSize.Height);
        return new Size(Size * 1.3, h);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var text = Text ?? "";
        var limit = ActualHeight;
        var typeface = new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        FormattedText Make(string s) => new(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, Size, Foreground, dpi);

        bool cut = text.Sum(StepOf) > limit;
        double y = 0;
        foreach (var c in text)
        {
            var step = StepOf(c);
            // 잘릴 때는 "⋮" 자리를 한 칸 남긴다
            if (y + step + (cut ? Step : 0) > limit) break;
            if (c != ' ')
            {
                var ft = Make(c.ToString());
                dc.DrawText(ft, new Point((ActualWidth - ft.Width) / 2, y));
            }
            y += step;
        }
        if (cut && y == 0 && limit >= Step)
        {
            // "⋮"까지는 못 넣어도 첫 글자는 들어가면 보여 준다(탭이 아주 많을 때 구분 단서)
            var first = text.FirstOrDefault(c => c != ' ');
            if (first != default(char))
            {
                var ft = Make(first.ToString());
                dc.DrawText(ft, new Point((ActualWidth - ft.Width) / 2, 0));
            }
        }
        else if (cut)
        {
            var dots = Make("⋮");
            dc.DrawText(dots, new Point((ActualWidth - dots.Width) / 2, y));
        }
    }
}
