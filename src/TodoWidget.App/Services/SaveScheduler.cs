using System.Windows.Threading;

namespace TodoWidget.App.Services;

/// <summary>변경이 잦아도 마지막 변경 1초 뒤에 한 번만 저장한다.</summary>
public class SaveScheduler
{
    readonly Action _save;
    readonly DispatcherTimer _timer;
    bool _pending;

    public SaveScheduler(Action save, TimeSpan delay)
    {
        _save = save;
        _timer = new DispatcherTimer { Interval = delay };
        _timer.Tick += (_, _) => Flush();
    }

    public void Request()
    {
        _pending = true;
        _timer.Stop();
        _timer.Start();
    }

    public void Flush()
    {
        _timer.Stop();
        if (!_pending) return;
        _pending = false;
        _save();
    }
}
