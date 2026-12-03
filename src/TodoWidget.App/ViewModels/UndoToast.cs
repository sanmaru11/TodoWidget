using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TodoWidget.App.ViewModels;

/// <summary>삭제 직후 5초 동안 "지웠어요 · 되돌리기"를 보여준다.</summary>
public partial class UndoToast : ObservableObject
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    Action? _pending;

    public UndoToast()
    {
        _timer.Tick += (_, _) => Hide();
    }

    [ObservableProperty] private string text = "";
    [ObservableProperty] private bool isVisible;

    /// <summary>항목·루틴 삭제 뒤 호출. restore는 "되돌리기"를 누르면 실행된다.</summary>
    public void Show(string deletedText, Action restore)
    {
        _pending = restore; // 먼저 지운 것은 되돌릴 수 없게 된다(한 번에 하나만)
        Text = $"\"{deletedText}\" 지웠어요";
        IsVisible = true;
        _timer.Stop();
        _timer.Start();
    }

    void Hide()
    {
        _timer.Stop();
        IsVisible = false;
        _pending = null;
    }

    [RelayCommand]
    private void Undo()
    {
        if (_pending == null) return;
        var restore = _pending;
        Hide();
        restore();
    }
}
