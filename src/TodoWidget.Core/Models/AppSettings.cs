namespace TodoWidget.Core;

public class AppSettings
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Height { get; set; } = 540;
    public bool Topmost { get; set; } = true;
    public int OpacityPercent { get; set; } = 95;
    public bool AutoStart { get; set; } = true;
    public bool DailyBackup { get; set; } = true;
    public string ToggleHotkey { get; set; } = "Ctrl+Alt+A";
}
