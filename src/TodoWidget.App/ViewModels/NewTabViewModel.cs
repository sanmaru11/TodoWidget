using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

public partial class SwatchViewModel : ObservableObject
{
    public SwatchViewModel(string key, string label, Brush brush) { Key = key; Label = label; Brush = brush; }
    public string Key { get; }
    public string Label { get; }
    public Brush Brush { get; }
    [ObservableProperty] private bool isSelected;
}

public partial class NewTabViewModel : ObservableObject
{
    readonly MainViewModel _main;

    public NewTabViewModel(MainViewModel main)
    {
        _main = main;
        // 새 탭에서 고를 수 있는 색은 6가지(기본색은 첫 "할 일" 탭 전용)
        foreach (var key in Palette.Keys.Where(k => k != "default"))
        {
            var c = Palette.Get(key);
            Swatches.Add(new SwatchViewModel(key, c.Name, BrushCache.Get(c.Mid)));
        }
        Reset();
    }

    public ObservableCollection<SwatchViewModel> Swatches { get; } = new();

    [ObservableProperty] private string name = "";

    public void Reset()
    {
        Name = "";
        Pick(Swatches[0]);
    }

    [RelayCommand]
    private void Pick(SwatchViewModel swatch)
    {
        foreach (var s in Swatches) s.IsSelected = s == swatch;
    }

    [RelayCommand]
    private void Create()
    {
        var color = Swatches.First(s => s.IsSelected).Key;
        var tab = _main.Editor.AddTab(Name, color);
        if (tab == null) return; // 이름이 비었으면 만들지 않는다
        _main.RebuildTabs();
        _main.Saver.Request();
        _main.CurrentTab = _main.Tabs.First(t => t.Model == tab);
        _main.Mode = ViewMode.Page;
    }

    [RelayCommand] private void Cancel() => _main.Mode = ViewMode.Page;
}
