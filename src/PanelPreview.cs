using System;
using System.Windows;
using System.Windows.Media;

namespace TaskbarMonitor;

/// <summary>Тот же рендерер и показания, что у рабочей панели, в масштабе окна настроек.</summary>
internal sealed class PanelPreview : FrameworkElement
{
    const double NativeScale = 48.0 / 60.0;
    const double MaxZoom = 2;
    readonly PanelRenderer _renderer = new();
    Sample _sample = Sample.Empty;
    Theme _theme = Theme.Light;
    Size _natural;

    public void Update(Settings settings, Sample sample, Theme theme)
    {
        _renderer.Settings = settings;
        _sample = sample;
        _theme = theme;
        var (width, height) = _renderer.Size(sample, NativeScale, Docked);
        var size = new Size(width, height);
        if (size != _natural)
        {
            _natural = size;
            InvalidateMeasure();
        }
        InvalidateVisual();
    }

    bool Docked => _renderer.Settings.Placement != Placement.Screen;

    protected override Size MeasureOverride(Size available) => new(
        Math.Min(available.Width, _natural.Width * MaxZoom),
        Math.Min(available.Height, _natural.Height * MaxZoom));

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Paint.Brush(_theme.Surface), null, new Rect(RenderSize));
        if (_natural.Width <= 0 || _natural.Height <= 0) return;
        double width = ActualWidth - 12, height = ActualHeight - 8;
        double zoom = Math.Min(MaxZoom, Math.Min(width / _natural.Width, height / _natural.Height));
        if (zoom <= 0) return;
        // Рисуем шрифт сразу в конечном размере: увеличенный DrawingGroup размывает мелкие цифры.
        double scale = NativeScale * zoom;
        var size = _renderer.Size(_sample, scale, Docked);
        if (size.Width > width || size.Height > height)
        {
            scale *= Math.Min(width / size.Width, height / size.Height);
            size = _renderer.Size(_sample, scale, Docked);
        }
        dc.PushTransform(new TranslateTransform(Math.Round((ActualWidth - size.Width) / 2), Math.Round((ActualHeight - size.Height) / 2)));
        _renderer.Draw(dc, _sample, PanelRenderer.Loads(_sample), _theme, scale,
            size.Width, size.Height, hover: false, docked: Docked);
        dc.Pop();
    }
}
