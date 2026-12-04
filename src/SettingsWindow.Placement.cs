using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace TaskbarMonitor;

internal enum PlacementExampleMode { Snap, AutoHide, OnTop, Fullscreen }

internal sealed partial class SettingsWindow
{
    /// <summary>Миниатюра рабочего стола для настройки размещения, с теми же датчиками, что в панели.</summary>
    sealed class PlacementExample : StackPanel
    {
        readonly Border _app, _bar, _indicator;
        readonly PanelPreview _monitor = new();
        readonly TextBlock _caption = Muted("", new Thickness(0, 9, 0, 0));
        Settings? _settings;
        Sample _sample = Sample.Empty;
        Theme _theme = Theme.Light;
        PlacementExampleMode? _lastMode;
        bool _lastEnabled;

        public PlacementExampleMode Mode { get; set; } = PlacementExampleMode.Snap;

        public PlacementExample()
        {
            var desktop = new Grid { Height = 142, ClipToBounds = true };
            desktop.SetResourceReference(BackgroundProperty, "UiDesktop");
            var document = new StackPanel { Margin = new Thickness(10, 12, 10, 0), HorizontalAlignment = HorizontalAlignment.Left };
            foreach (int width in new[] { 47, 105, 78 })
            {
                var line = new Border
                {
                    Height = 3, Width = width, CornerRadius = new CornerRadius(1.5),
                    HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 6)
                };
                line.SetResourceReference(Border.BackgroundProperty, "UiLine");
                document.Children.Add(line);
            }

            _app = Card(document, 0);
            _bar = new Border { Height = 30, VerticalAlignment = VerticalAlignment.Bottom, BorderThickness = new Thickness(0, 1, 0, 0) };
            _bar.SetResourceReference(Border.BackgroundProperty, "UiWindow");
            _bar.SetResourceReference(Border.BorderBrushProperty, "UiLine");
            _indicator = Card(_monitor, 0);
            _indicator.Width = 192;
            _indicator.Height = 27;
            _indicator.CornerRadius = new CornerRadius(3);
            desktop.Children.Add(_app);
            desktop.Children.Add(_bar);
            desktop.Children.Add(_indicator);
            Children.Add(Card(desktop, 0));
            AutomationProperties.SetLiveSetting(_caption, AutomationLiveSetting.Polite);
            Children.Add(_caption);
            IsVisibleChanged += (_, _) => { if (IsVisible && _settings != null) Update(_settings, _sample, _theme); };
        }

        public void Update(Settings settings, Sample sample, Theme theme)
        {
            _settings = settings;
            _sample = sample;
            _theme = theme;
            if (!IsVisible) return;
            bool enabled = Mode switch
            {
                PlacementExampleMode.Snap => settings.SnapToTaskbar,
                PlacementExampleMode.AutoHide => settings.StayWhenTaskbarHides,
                PlacementExampleMode.OnTop => settings.OnTop,
                _ => settings.HideInFullscreen
            };
            if (_lastMode != Mode || _lastEnabled != enabled)
            {
                bool full = Mode == PlacementExampleMode.Fullscreen;
                bool overlap = Mode == PlacementExampleMode.OnTop;
                bool detached = Mode == PlacementExampleMode.Snap && !enabled;
                _app.Margin = full ? new Thickness(0) : overlap ? new Thickness(18, 12, 18, 18) : new Thickness(16, 11, 60, 42);
                _app.CornerRadius = new CornerRadius(full ? 0 : 4);
                Panel.SetZIndex(_app, overlap && !enabled ? 3 : 1);
                Panel.SetZIndex(_indicator, 2);
                _bar.Visibility = full || Mode == PlacementExampleMode.AutoHide ? Visibility.Hidden : Visibility.Visible;
                _indicator.Visibility = (Mode == PlacementExampleMode.AutoHide && !enabled) || (full && enabled)
                    ? Visibility.Hidden : Visibility.Visible;
                _indicator.VerticalAlignment = overlap ? VerticalAlignment.Center : VerticalAlignment.Bottom;
                _indicator.HorizontalAlignment = overlap ? HorizontalAlignment.Center : HorizontalAlignment.Right;
                _indicator.Margin = detached ? new Thickness(3, 0, 14, 35) : new Thickness(3, 0, 5, 2);
                _caption.Text = Strings.PlacementBehavior(Mode, enabled);
                _lastMode = Mode;
                _lastEnabled = enabled;
            }
            if (_indicator.IsVisible) _monitor.Update(settings, sample, theme);
        }
    }
}
