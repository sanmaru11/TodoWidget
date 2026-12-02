using System.Windows.Threading;
using Microsoft.Win32;
using TodoWidget.Core;

namespace TodoWidget.App.Services;

/// <summary>켜 둔 채 자정을 넘기거나 절전에서 깨어났을 때 날짜가 바뀌었는지 확인해 알려준다.</summary>
public class DayWatcher : IDisposable
{
    readonly IClock _clock;
    readonly Action _onDayChanged;
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMinutes(1) };
    readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    DateOnly _lastDay;

    public DayWatcher(IClock clock, Action onDayChanged)
    {
        _clock = clock;
        _onDayChanged = onDayChanged;
        _lastDay = clock.Today;
        _timer.Tick += (_, _) => Check();
        _timer.Start();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    // 이 이벤트는 다른 스레드에서 오므로 화면 스레드로 넘긴다
    void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) _ui.BeginInvoke(new Action(Check));
    }

    public void Check()
    {
        var today = _clock.Today;
        if (today == _lastDay) return;
        _lastDay = today;
        _onDayChanged();
    }

    public void Dispose()
    {
        _timer.Stop();
        SystemEvents.PowerModeChanged -= OnPowerModeChanged; // 정적 이벤트라 해제하지 않으면 계속 남는다
    }
}
