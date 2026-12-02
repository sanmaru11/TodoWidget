using System.Reflection;

namespace TodoWidget.App;

public static class AppInfo
{
    /// <summary>프로그램을 내려받을 수 있는 저장소 주소. 정해지면 여기에 넣는다(비어 있으면 설정 화면에 "아직 없어요"로 보인다).</summary>
    public const string ReleaseUrl = "https://github.com/sanmaru11/TodoWidget/releases/latest";

    public static string Version
    {
        get
        {
            var v = Assembly.GetEntryAssembly()?.GetName().Version;
            return v == null ? "" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }
}
