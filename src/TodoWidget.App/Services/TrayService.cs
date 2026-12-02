using System.Runtime.InteropServices;
using SD = System.Drawing;
using WF = System.Windows.Forms;

namespace TodoWidget.App.Services;

public class TrayService : IDisposable
{
    readonly WF.NotifyIcon _icon;

    public TrayService(Action toggle, Action exit)
    {
        var menu = new WF.ContextMenuStrip();
        menu.Items.Add("열기/숨기기", null, (_, _) => toggle());
        menu.Items.Add("종료", null, (_, _) => exit());
        _icon = new WF.NotifyIcon
        {
            Icon = MakeIcon(),
            Text = "할 일 위젯",
            ContextMenuStrip = menu,
            Visible = true
        };
        _icon.MouseClick += (_, e) => { if (e.Button == WF.MouseButtons.Left) toggle(); };
    }

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);

    // 아이콘 파일 없이 라일락 원 + 체크 모양을 그려서 쓴다
    static SD.Icon MakeIcon()
    {
        using var bmp = new SD.Bitmap(32, 32);
        using (var g = SD.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
            using var fill = new SD.SolidBrush(SD.ColorTranslator.FromHtml("#8A6FE8"));
            g.FillEllipse(fill, 1, 1, 30, 30);
            using var pen = new SD.Pen(SD.Color.White, 3.5f) { StartCap = SD.Drawing2D.LineCap.Round, EndCap = SD.Drawing2D.LineCap.Round, LineJoin = SD.Drawing2D.LineJoin.Round };
            g.DrawLines(pen, new[] { new SD.Point(9, 17), new SD.Point(14, 22), new SD.Point(23, 11) });
        }
        var h = bmp.GetHicon();
        var icon = (SD.Icon)SD.Icon.FromHandle(h).Clone();
        DestroyIcon(h);
        return icon;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
