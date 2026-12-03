using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.App.Services;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

/// <summary>탭 관리 줄 하나. 이름·색·순서·삭제.</summary>
public partial class TabRowViewModel : ObservableObject
{
    readonly TabViewModel _tab;
    readonly MainViewModel _main;

    public TabRowViewModel(TabViewModel tab, MainViewModel main) { _tab = tab; _main = main; }

    public TabViewModel Tab => _tab;

    // 빈 이름이면 RenameTab이 무시하고, 곧바로 다시 읽어 원래 이름으로 돌아온다
    public string Name
    {
        get => _tab.Model.Name;
        set
        {
            _main.Editor.RenameTab(_tab.Model, value);
            _main.Changed(_tab);
            OnPropertyChanged();
        }
    }

    public Brush ColorBrush => BrushCache.Get(Palette.Get(_tab.Model.ColorKey).Bg);
    public string ColorLabel => "색 바꾸기: " + Palette.Get(_tab.Model.ColorKey).Name;
    public bool CanDelete => _main.Tabs.Count > 1;
    public string DeleteMessage => $"\"{_tab.Model.Name}\" 탭과 안의 항목 {_tab.Model.Items.Count}개를 지울까요?";

    [ObservableProperty] private bool isConfirmingDelete;

    public void Update()
    {
        OnPropertyChanged(string.Empty);
        AskDeleteCommand.NotifyCanExecuteChanged(); // 탭이 1개가 되면 삭제 버튼을 끈다
    }

    [RelayCommand]
    private void CycleColor()
    {
        var keys = Palette.Keys.ToList();
        var next = keys[(keys.IndexOf(_tab.Model.ColorKey) + 1) % keys.Count];
        _main.Editor.SetTabColor(_tab.Model, next);
        _main.Changed(_tab);
        OnPropertyChanged(nameof(ColorBrush));
        OnPropertyChanged(nameof(ColorLabel));
    }

    [RelayCommand] private void MoveUp() => Move(-1);
    [RelayCommand] private void MoveDown() => Move(1);

    void Move(int delta)
    {
        _main.Editor.MoveTab(_main.Tabs.IndexOf(_tab), delta);
        _main.RebuildTabs();
        _main.Saver.Request();
    }

    [RelayCommand(CanExecute = nameof(CanDelete))]
    private void AskDelete()
    {
        OnPropertyChanged(nameof(DeleteMessage));
        IsConfirmingDelete = true;
    }

    [RelayCommand] private void CancelDelete() => IsConfirmingDelete = false;

    [RelayCommand]
    private void ConfirmDelete()
    {
        IsConfirmingDelete = false;
        if (!_main.Editor.DeleteTab(_tab.Model)) return; // 마지막 탭은 BoardEditor가 거부
        _main.RebuildTabs();
        _main.Saver.Request();
    }
}

public partial class SettingsViewModel : ObservableObject
{
    readonly MainViewModel _main;
    readonly AutostartService _autostart = new();
    readonly Dictionary<TabViewModel, TabRowViewModel> _rows = new();
    string? _lastExportPath;

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        RefreshRows();
        RefreshRoutines();
    }

    // ---- 창 ----
    public bool Topmost
    {
        get => _main.Topmost;
        set { _main.Topmost = value; OnPropertyChanged(); _main.SaveSettings(); }
    }

    /// <summary>슬라이더(40~100, 5단위)와 연결. 창에는 바로 반영된다.</summary>
    public double OpacityValue
    {
        get => _main.OpacityPercent;
        set
        {
            _main.OpacityPercent = (int)Math.Clamp(Math.Round(value / 5) * 5, 40, 100);
            OnPropertyChanged();
            OnPropertyChanged(nameof(OpacityText));
            _main.SaveSettings();
        }
    }

    public string OpacityText => $"{_main.OpacityPercent}%";

    public bool AutoStart
    {
        get => _main.Settings.AutoStart;
        set
        {
            _main.Settings.AutoStart = value;
            try { _autostart.Set(value); }
            catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                _main.Notice = "자동 실행 설정을 바꾸지 못했어요";
            }
            OnPropertyChanged();
            _main.SaveSettings();
        }
    }

    // ---- 단축키(이번 버전은 표시만) ----
    public string ToggleHotkeyText => _main.Settings.ToggleHotkey.Replace("+", " + ");
    [ObservableProperty] private string hotkeyStatus = "";

    // ---- 탭 관리 ----
    public ObservableCollection<TabRowViewModel> TabRows { get; } = new();

    public void RefreshRows()
    {
        foreach (var gone in _rows.Keys.Where(k => !_main.Tabs.Contains(k)).ToList()) _rows.Remove(gone);
        var desired = new List<TabRowViewModel>();
        foreach (var t in _main.Tabs)
        {
            if (!_rows.TryGetValue(t, out var row)) _rows[t] = row = new TabRowViewModel(t, _main);
            row.Update();
            desired.Add(row);
        }
        CollectionSync.Apply(TabRows, desired);
    }

    // ---- 루틴 관리 ----
    public ObservableCollection<RoutineSettingRowViewModel> RoutineRows { get; } = new();
    public bool HasNoRoutines => RoutineRows.Count == 0;
    RoutineFormViewModel? _routineAddForm;
    public RoutineFormViewModel RoutineAddForm => _routineAddForm ??= new RoutineFormViewModel(_main.AddRoutine, () => RoutineAddOpen = false);
    [ObservableProperty] private bool routineAddOpen;
    public UndoToast Undo => _main.Undo;

    public void RefreshRoutines()
    {
        RoutineRows.Clear();
        foreach (var r in _main.Data.Routines) RoutineRows.Add(new RoutineSettingRowViewModel(r, _main));
        OnPropertyChanged(nameof(HasNoRoutines));
    }

    [RelayCommand]
    private void OpenRoutineAdd()
    {
        RoutineAddForm.Load("", Array.Empty<DayOfWeek>());
        RoutineAddOpen = true;
    }

    // ---- 데이터 ----
    public string DataPath => _main.DataPath;
    public bool DailyBackup
    {
        get => _main.Settings.DailyBackup;
        set { _main.Settings.DailyBackup = value; OnPropertyChanged(); _main.SaveSettings(); }
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var folder = Path.GetDirectoryName(_main.DataPath);
        if (folder != null && Directory.Exists(folder)) Process.Start("explorer.exe", $"\"{folder}\"");
    }

    // ---- 버전 관리 ----
    public string VersionText => "v" + AppInfo.Version;
    public bool HasDownloadUrl => AppInfo.ReleaseUrl.Length > 0;
    public string DownloadUrl => AppInfo.ReleaseUrl;

    [RelayCommand(CanExecute = nameof(HasDownloadUrl))]
    private void OpenDownload() =>
        Process.Start(new ProcessStartInfo(AppInfo.ReleaseUrl) { UseShellExecute = true });

    [RelayCommand]
    private void OpenLicenses()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "licenses");
        if (Directory.Exists(folder)) Process.Start("explorer.exe", $"\"{folder}\"");
    }

    // ---- 엑셀 내보내기 ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsThisMonth), nameof(IsLast3Months), nameof(IsAllRange))]
    private ExportRange exportRange = ExportRange.Last3Months;

    public bool IsThisMonth => ExportRange == ExportRange.ThisMonth;
    public bool IsLast3Months => ExportRange == ExportRange.Last3Months;
    public bool IsAllRange => ExportRange == ExportRange.All;

    [RelayCommand] private void SetRange(ExportRange range) => ExportRange = range;

    public string SuggestedFileName => ExcelExporter.DefaultFileName(_main.Clock.Today);

    [ObservableProperty] private string exportMessage = "";
    [ObservableProperty] private bool exportSucceeded;
    public bool HasExportMessage => ExportMessage.Length > 0;
    partial void OnExportMessageChanged(string value) => OnPropertyChanged(nameof(HasExportMessage));

    public void ExportTo(string path)
    {
        try
        {
            _main.Saver.Flush();
            new ExcelExporter(_main.Clock).Export(_main.Data, ExportRange, path);
            _lastExportPath = path;
            ExportSucceeded = true;
            ExportMessage = "엑셀 파일을 만들었어요";
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            _lastExportPath = null;
            ExportSucceeded = false;
            ExportMessage = "파일을 저장하지 못했어요. 엑셀에서 같은 파일이 열려 있는지 확인해 주세요.";
        }
    }

    [RelayCommand]
    private void OpenExportFolder()
    {
        if (_lastExportPath != null) Process.Start("explorer.exe", $"/select,\"{_lastExportPath}\"");
    }

    [RelayCommand]
    private void OpenExportFile()
    {
        if (_lastExportPath != null) Process.Start(new ProcessStartInfo(_lastExportPath) { UseShellExecute = true });
    }

    [RelayCommand] private void DismissExport() => ExportMessage = "";
}

/// <summary>설정의 루틴 관리 한 줄. 오늘 해당하지 않는 루틴도 여기서 고치고 지운다.</summary>
public partial class RoutineSettingRowViewModel : ObservableObject
{
    readonly Routine _routine;
    readonly MainViewModel _main;

    public RoutineSettingRowViewModel(Routine routine, MainViewModel main)
    {
        _routine = routine;
        _main = main;
        Form = new RoutineFormViewModel((t, d) => main.EditRoutine(routine, t, d), () => IsEditing = false);
    }

    public string Text => _routine.Text;
    public string DaysText => RoutineRules.DaysText(_routine.Days);
    public RoutineFormViewModel Form { get; }
    [ObservableProperty] private bool isEditing;

    [RelayCommand]
    private void Edit()
    {
        Form.Load(_routine.Text, _routine.Days);
        IsEditing = true;
    }

    [RelayCommand] private void Delete() => _main.DeleteRoutine(_routine);
}
