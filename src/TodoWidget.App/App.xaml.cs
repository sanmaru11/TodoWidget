using System.IO;
using System.Windows;
using TodoWidget.App.Services;
using TodoWidget.App.ViewModels;
using TodoWidget.App.Views;
using TodoWidget.Core;

namespace TodoWidget.App;

public partial class App : Application
{
    public static bool IsExiting { get; private set; }

    Mutex? _singleInstance;
    TodoStore _store = null!;
    MainViewModel _vm = null!;
    MainWindow _window = null!;
    TrayService _tray = null!;
    HotkeyService _hotkey = null!;
    DayWatcher _dayWatcher = null!;
    bool _cleanedUp;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 두 개가 뜨면 서로 todo.json을 덮어써 데이터가 사라질 수 있다
        _singleInstance = new Mutex(true, @"Local\TodoWidget.SingleInstance", out var isFirst);
        if (!isFirst) { IsExiting = true; Shutdown(); return; }

        // 개발·점검용: --data <폴더>로 다른 데이터 폴더를 쓸 수 있다
        var dataArg = Array.IndexOf(e.Args, "--data");
        var folder = dataArg >= 0 && dataArg + 1 < e.Args.Length
            ? e.Args[dataArg + 1]
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "TodoWidget");
        var clock = new SystemClock();
        _store = new TodoStore(folder, clock);
        var load = _store.Load();
        var settings = _store.LoadSettings();

        try
        {
            // 복구한 데이터를 먼저 되살려 두어야, 깨진 파일이 오늘 백업으로 복사되지 않는다
            if (load.RecoveredFromBackup) _store.Save(load.Data);
            if (settings.DailyBackup) _store.BackupIfNeeded();
        }
        catch (IOException) { /* 백업 실패로 앱이 못 켜지면 안 된다 */ }

        var saver = new SaveScheduler(SaveNow, TimeSpan.FromSeconds(1));
        _vm = new MainViewModel(load.Data, settings, saver, clock)
        {
            DataPath = _store.DataPath,
            SaveSettings = SaveSettingsNow
        };
#if !DEBUG
        // 설정과 실제 등록 상태를 맞춘다(개발 중 빌드는 레지스트리를 건드리지 않는다)
        try
        {
            var autostart = new AutostartService();
            if (settings.AutoStart != autostart.IsEnabled()) autostart.Set(settings.AutoStart);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.Security.SecurityException) { }
#endif
        if (load.RecoveredFromBackup)
            _vm.Notice = $"저장 파일을 읽지 못해 {load.BackupName} 백업을 불러왔어요";
        else if (load.NewerThanApp)
            _vm.Notice = "더 새로운 버전에서 저장한 파일이에요. 원본은 todo.from-v*.json으로 보관했어요";

        _window = new MainWindow(_vm);
        WindowPlacement.Restore(_window, settings);
        _tray = new TrayService(ToggleWindow, ExitApp);
        SessionEnding += (_, _) => Cleanup();

        _hotkey = new HotkeyService();
        if (!_hotkey.Register(_window, settings.ToggleHotkey, ToggleWindow))
            _vm.SettingsPanel.HotkeyStatus = "사용 중"; // 다른 프로그램이 쓰고 있다
        _dayWatcher = new DayWatcher(clock, _vm.Refresh);

        _window.Show();
    }

    void SaveSettingsNow()
    {
        WindowPlacement.Capture(_window, _vm.Settings);
        try { _store.SaveSettings(_vm.Settings); } catch (IOException) { }
    }

    void SaveNow()
    {
        try { _store.Save(_vm.Data); }
        catch (IOException) { _vm.Notice = "저장하지 못했어요. 다음 변경 때 다시 시도할게요"; }
    }

    void ToggleWindow()
    {
        if (_window.IsVisible) { _window.Hide(); return; }
        _window.Show();
        _window.Activate();
    }

    void ExitApp()
    {
        Cleanup();
        Shutdown();
    }

    void Cleanup()
    {
        if (_cleanedUp) return;
        _cleanedUp = true;
        IsExiting = true;
        _vm.Saver.Flush();
        WindowPlacement.Capture(_window, _vm.Settings);
        try { _store.SaveSettings(_vm.Settings); } catch (IOException) { }
        _hotkey.Dispose();
        _dayWatcher.Dispose();
        _tray.Dispose();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
