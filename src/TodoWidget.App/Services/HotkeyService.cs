using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace TodoWidget.App.Services;

/// <summary>전역 단축키(RegisterHotKey). 다른 프로그램이 이미 쓰고 있으면 등록에 실패한다.</summary>
public class HotkeyService : IDisposable
{
    const int WmHotkey = 0x0312;
    const int HotkeyId = 0x7701;
    const uint ModAlt = 1, ModControl = 2, ModShift = 4, ModWin = 8, ModNoRepeat = 0x4000;

    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    HwndSource? _source;
    IntPtr _handle;
    Action? _onPressed;
    bool _registered;

    /// <summary>"Ctrl+Alt+A" 같은 문자열을 등록한다. 해석하지 못하거나 이미 쓰는 키면 false.</summary>
    public bool Register(Window window, string gesture, Action onPressed)
    {
        if (!TryParse(gesture, out var modifiers, out var vk)) return false;

        _handle = new WindowInteropHelper(window).EnsureHandle(); // 창을 아직 안 보여도 핸들을 만든다
        _source = HwndSource.FromHwnd(_handle);
        _source?.AddHook(WndProc);
        _onPressed = onPressed;
        _registered = RegisterHotKey(_handle, HotkeyId, modifiers | ModNoRepeat, vk);
        return _registered;
    }

    IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            _onPressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public static bool TryParse(string gesture, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;
        foreach (var raw in (gesture ?? "").Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl": case "control": modifiers |= ModControl; break;
                case "alt": modifiers |= ModAlt; break;
                case "shift": modifiers |= ModShift; break;
                case "win": modifiers |= ModWin; break;
                default:
                    if (vk != 0 || !Enum.TryParse<Key>(raw, true, out var key)) return false;
                    vk = (uint)KeyInterop.VirtualKeyFromKey(key);
                    break;
            }
        }
        return vk != 0 && modifiers != 0; // 수식키 없이 글자 하나만으로는 전역 단축키로 쓰지 않는다
    }

    public void Dispose()
    {
        if (_registered) UnregisterHotKey(_handle, HotkeyId);
        _registered = false;
        _source?.RemoveHook(WndProc);
        _source = null;
    }
}
