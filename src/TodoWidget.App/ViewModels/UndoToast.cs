using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

/// <summary>삭제 직후 5초 동안 "지웠어요 · 되돌리기"를 보여준다.</summary>
public partial class UndoToast : ObservableObject
{
    readonly Action<DeletedItem> _restore;
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(5) };
    DeletedItem? _pending;

    public UndoToast(Action<DeletedItem> restore)
    {
        _restore = restore;
        _timer.Tick += (_, _) => Hide();
    }

    [ObservableProperty] private string text = "";
    [ObservableProperty] private bool isVisible;

    public void Show(DeletedItem deleted)
    {
        _pending = deleted; // 먼저 지운 것은 되돌릴 수 없게 된다(한 번에 하나만)
        Text = $"\"{deleted.Item.Text}\" 지웠어요";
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
        var d = _pending;
        Hide();
        _restore(d);
    }
}
