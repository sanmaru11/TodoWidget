using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.App.Services;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

public enum ViewMode { Page, Settings, NewTab }

public partial class MainViewModel : ObservableObject
{
    public TodoData Data { get; }
    public AppSettings Settings { get; }
    public SaveScheduler Saver { get; }
    public IClock Clock { get; }
    public BoardEditor Editor { get; }
    public ObservableCollection<TabViewModel> Tabs { get; } = new();
    public UndoToast Undo { get; }
    public SettingsViewModel SettingsPanel { get; }
    public NewTabViewModel NewTabPanel { get; }
    public RoutineCardViewModel Routines { get; }

    /// <summary>todo.json의 전체 경로(설정 화면에 보여준다). App이 채운다.</summary>
    public string DataPath { get; set; } = "";
    /// <summary>설정이 바뀌면 바로 settings.json에 쓰도록 App이 연결한다.</summary>
    public Action SaveSettings { get; set; } = () => { };

    public MainViewModel(TodoData data, AppSettings settings, SaveScheduler saver, IClock clock)
    {
        Data = data;
        Settings = settings;
        Saver = saver;
        Clock = clock;
        Editor = new BoardEditor(data, clock, () => Guid.NewGuid().ToString("N"));
        Undo = new UndoToast();
        topmost = settings.Topmost;
        opacityPercent = settings.OpacityPercent;
        foreach (var tab in data.Tabs) Tabs.Add(new TabViewModel(tab, this));
        CurrentTab = Tabs[0];
        SettingsPanel = new SettingsViewModel(this);
        NewTabPanel = new NewTabViewModel(this);
        Routines = new RoutineCardViewModel(this);
    }

    [ObservableProperty] private bool topmost;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowOpacity))]
    private int opacityPercent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string notice = "";

    [ObservableProperty] private TabViewModel? currentTab;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPage), nameof(ShowSettings), nameof(ShowNewTab))]
    private ViewMode mode;

    public bool ShowPage => Mode == ViewMode.Page;
    public bool ShowSettings => Mode == ViewMode.Settings;
    public bool ShowNewTab => Mode == ViewMode.NewTab;

    public double WindowOpacity => OpacityPercent / 100.0;
    public bool HasNotice => Notice.Length > 0;

    partial void OnTopmostChanged(bool value) => Settings.Topmost = value;
    partial void OnOpacityPercentChanged(int value) => Settings.OpacityPercent = value;

    partial void OnCurrentTabChanged(TabViewModel? oldValue, TabViewModel? newValue)
    {
        if (oldValue != null) oldValue.IsSelected = false;
        if (newValue != null) newValue.IsSelected = true;
    }

    [RelayCommand] private void DismissNotice() => Notice = "";

    [RelayCommand]
    private void SelectTab(TabViewModel tab)
    {
        CurrentTab = tab;
        Mode = ViewMode.Page;
    }

    [RelayCommand]
    private void ToggleSettings()
    {
        if (Mode != ViewMode.Settings) SettingsPanel.RefreshRows();
        Mode = Mode == ViewMode.Settings ? ViewMode.Page : ViewMode.Settings;
    }

    [RelayCommand]
    private void ShowNewTabForm()
    {
        NewTabPanel.Reset();
        Mode = ViewMode.NewTab;
    }

    [RelayCommand] private void ClosePanel() => Mode = ViewMode.Page;
    [RelayCommand] private void PrevTab() => MoveSelection(-1);
    [RelayCommand] private void NextTab() => MoveSelection(1);

    // 끝에서 한 번 더 넘기면 반대쪽 끝으로 돈다
    void MoveSelection(int delta)
    {
        if (CurrentTab == null || Tabs.Count == 0) return;
        var i = (Tabs.IndexOf(CurrentTab) + delta + Tabs.Count) % Tabs.Count;
        CurrentTab = Tabs[i];
        Mode = ViewMode.Page;
    }

    /// <summary>탭을 더하거나 지우거나 옮긴 뒤, 화면용 목록을 모델(Data.Tabs)과 맞춘다.</summary>
    public void RebuildTabs()
    {
        var desired = Data.Tabs.Select(t => Tabs.FirstOrDefault(x => x.Model == t) ?? new TabViewModel(t, this)).ToList();
        CollectionSync.Apply(Tabs, desired);
        if (CurrentTab == null || !Tabs.Contains(CurrentTab)) CurrentTab = Tabs[0];
        SettingsPanel.RefreshRows();
    }

    /// <summary>날짜가 바뀌었을 때 등 전체를 다시 계산한다.</summary>
    public void Refresh()
    {
        foreach (var t in Tabs) t.Refresh();
        Routines.Refresh();
    }

    public bool EditRoutine(Routine r, string text, List<DayOfWeek> days)
    {
        if (!Editor.EditRoutine(r, text, days)) return false;
        RoutinesChanged();
        return true;
    }

    public bool AddRoutine(string text, List<DayOfWeek> days)
    {
        if (Editor.AddRoutine(text, days) == null) return false;
        RoutinesChanged();
        return true;
    }

    /// <summary>확인 없이 지우고 5초 동안 되돌리기를 띄운다.</summary>
    public void DeleteRoutine(Routine r)
    {
        var deleted = Editor.DeleteRoutine(r);
        Undo.Show(r.Text, () => { Editor.Restore(deleted); RoutinesChanged(); });
        RoutinesChanged();
    }

    /// <summary>루틴을 바꾼 뒤 호출: 저장을 예약하고 카드를 다시 그린다.</summary>
    public void RoutinesChanged()
    {
        Saver.Request();
        Routines.Refresh();
        SettingsPanel.RefreshRoutines();
    }

    /// <summary>편집 뒤 호출: 저장을 예약하고 그 탭을 다시 그린다.</summary>
    public void Changed(TabViewModel tab)
    {
        Saver.Request();
        tab.Refresh();
        foreach (var t in Tabs) t.RefreshHint(); // 다른 탭의 안내 문구도 함께 갱신
    }
}
