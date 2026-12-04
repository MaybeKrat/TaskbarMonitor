using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using static TaskbarMonitor.Native;
using static TaskbarMonitor.Paint;

namespace TaskbarMonitor;

/// <summary>Общая карточка показаний. Пока над ней курсор, она остаётся открытой.</summary>
internal sealed class DetailsFlyout : IDisposable
{
    const string ClassName = "TaskbarMonitorDetails";
    const double PanelGap = 8;   // px при 125%

    readonly DetailsRenderer _renderer = new();
    readonly LayeredCanvas _canvas = new();
    readonly WndProc _wndProc;
    readonly IntPtr _instance;
    IntPtr _hwnd;
    RECT _bounds;
    double _scale;
    Sample _sample = Sample.Empty;
    Theme _theme = Theme.Light;
    bool _rings, _visible, _tracking;

    public bool IsPointerOver { get; private set; }
    public event Action<bool>? PointerOverChanged;
    public event Action<POINT>? ContextMenuRequested;

    public DetailsFlyout(IntPtr instance)
    {
        _instance = instance;
        _wndProc = WindowProc;
        var wc = new WNDCLASSEX
        {
            cbSize = Marshal.SizeOf<WNDCLASSEX>(), lpfnWndProc = _wndProc, hInstance = instance,
            lpszClassName = ClassName, hCursor = LoadCursor(IntPtr.Zero, new IntPtr(IDC_ARROW))
        };
        if (RegisterClassEx(ref wc) == 0) throw new Win32Exception();
        _hwnd = CreateWindowEx(WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE,
            ClassName, "TaskbarMonitor", WS_POPUP, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, instance, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
        {
            var error = new Win32Exception();
            UnregisterClass(ClassName, instance);
            throw error;
        }
    }

    /// <summary>Учитывает тень и обе стороны панели, в том числе на мониторе с отрицательными координатами.</summary>
    public void Show(Sample s, Theme t, double k, RECT panel, RECT area, bool rings)
    {
        int roomWidth = area.Right - area.Left, roomHeight = area.Bottom - area.Top;
        if (_hwnd == IntPtr.Zero || roomWidth <= 0 || roomHeight <= 0 || !double.IsFinite(k) || k <= 0) { Hide(); return; }
        var (w, h) = _renderer.Size(s, k);
        if (w > roomWidth || h > roomHeight)
        {
            // Оставляем по пикселю на округление размеров при дробном DPI.
            k *= Math.Min((roomWidth - 1.0) / w, (roomHeight - 1.0) / h);
            if (Math.Round(CardShadow * k) <= Math.Round(2 * k)) { Hide(); return; }
            (w, h) = _renderer.Size(s, k);
            if (w > roomWidth || h > roomHeight) { Hide(); return; }
        }
        int shadow = (int)Math.Round(CardShadow * k), gap = (int)Math.Round(PanelGap * k);
        int x = Math.Clamp((int)(((long)panel.Left + panel.Right - w) / 2), area.Left, area.Right - w);
        int above = panel.Top - gap - h + shadow, below = panel.Bottom + gap - shadow;
        int y = above >= area.Top || (below + h > area.Bottom && panel.Top - area.Top >= area.Bottom - panel.Bottom)
            ? above : below;
        y = Math.Clamp(y, area.Top, area.Bottom - h);
        bool moved = !_visible || x != _bounds.Left || y != _bounds.Top || w != _bounds.Right - _bounds.Left || h != _bounds.Bottom - _bounds.Top;
        bool redraw = moved || k != _scale || !ReferenceEquals(_sample, s) || !ReferenceEquals(_theme, t) || _rings != rings;
        _sample = s;
        _theme = t;
        _scale = k;
        _rings = rings;
        _bounds = new RECT { Left = x, Top = y, Right = x + w, Bottom = y + h };
        _visible = true;
        if (redraw) Render();
        if (moved) SetWindowPos(_hwnd, HWND_TOPMOST, x, y, w, h, SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    bool Contains(POINT screen) => _visible &&
        _renderer.Contains(new Point(screen.X - _bounds.Left, screen.Y - _bounds.Top), _scale);

    void Render()
    {
        int w = _bounds.Right - _bounds.Left, h = _bounds.Bottom - _bounds.Top;
        _canvas.Present(_hwnd, w, h, dc => _renderer.Draw(dc, _sample, _theme, _scale, w, h, _rings));
    }

    void SetPointerOver(bool inside)
    {
        if (inside == IsPointerOver) return;
        IsPointerOver = inside;
        PointerOverChanged?.Invoke(inside);
    }

    IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            switch (msg)
            {
                case WM_MOUSEACTIVATE:
                    return new IntPtr(MA_NOACTIVATE);
                case WM_NCHITTEST:
                    return new IntPtr(Contains(MessagePoint(lParam)) ? HTCLIENT : HTTRANSPARENT);
                case WM_CONTEXTMENU:
                    if (_visible) ContextMenuRequested?.Invoke(ContextMenuPoint(lParam, _bounds));
                    return IntPtr.Zero;
                case WM_MOUSEMOVE:
                    if (!_visible) break;
                    if (!_tracking)
                    {
                        var track = new TRACKMOUSEEVENT { cbSize = Marshal.SizeOf<TRACKMOUSEEVENT>(), dwFlags = TME_LEAVE, hwndTrack = hwnd };
                        _tracking = TrackMouseEvent(ref track);
                    }
                    var move = MessagePoint(lParam);
                    SetPointerOver(_renderer.Contains(new Point(move.X, move.Y), _scale));
                    return IntPtr.Zero;
                case WM_MOUSELEAVE:
                    _tracking = false;
                    SetPointerOver(false);
                    return IntPtr.Zero;
            }
        }
        catch (Exception e) { Log.Error(e); }
        return DefWindowProc(hwnd, msg, wParam, lParam);
    }

    public void Hide()
    {
        if (!_visible) return;
        _visible = _tracking = IsPointerOver = false;
        ShowWindow(_hwnd, SW_HIDE);
    }

    public void Dispose()
    {
        if (_hwnd == IntPtr.Zero) return;
        Hide();
        DestroyWindow(_hwnd);
        _hwnd = IntPtr.Zero;
        UnregisterClass(ClassName, _instance);
        _canvas.Dispose();
    }
}
