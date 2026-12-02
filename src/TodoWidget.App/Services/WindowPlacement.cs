using System.Windows;
using TodoWidget.Core;

namespace TodoWidget.App.Services;

public static class WindowPlacement
{
    /// <summary>그림자가 잘리지 않게 카드 둘레에 둔 투명 여백(창 크기 = 카드 + 2×여백).</summary>
    public const double Margin = 24;
    public const double MinPage = 360, MaxPage = 740;

    public static void Restore(Window w, AppSettings s)
    {
        w.Height = Math.Clamp(s.Height, MinPage, MaxPage) + 2 * Margin;

        var work = SystemParameters.WorkArea; // 주 모니터
        double left = s.Left, top = s.Top;
        bool firstRun = left == 0 && top == 0;

        // 창 윗부분(끌어서 옮기는 곳)이 어느 화면에도 안 걸리면 되돌린다
        var grab = new Point(left + w.Width / 2, top + Margin + 20);
        var screens = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (firstRun || !screens.Contains(grab))
        {
            left = work.Right - w.Width - 16;
            top = work.Top + 40;
        }
        w.Left = left;
        w.Top = Math.Max(work.Top - Margin, Math.Min(top, work.Bottom - w.Height));
    }

    public static void Capture(Window w, AppSettings s)
    {
        s.Left = w.Left;
        s.Top = w.Top;
        s.Height = Math.Clamp(w.Height - 2 * Margin, MinPage, MaxPage);
    }
}
