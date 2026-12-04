using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace TaskbarMonitor;

/// <summary>Редактор работающей панели. Все изменения применяются и сохраняются сразу.</summary>
internal sealed partial class SettingsWindow : Window
{
    readonly Func<Settings> _get;
    readonly Action<Settings> _apply;
    readonly PanelPreview _preview = new();
    readonly PlacementExample _example = new();
    readonly Grid _devices = new(), _order = new();
    readonly Dictionary<Sensor, Border> _cards = [];
    readonly Dictionary<Sensor, TextBlock> _names = [];
    readonly Dictionary<Sensor, DockPanel> _orderRows = [];
    Action? _syncControls;
    Settings? _shown;
    bool _syncing;

    public SettingsWindow(Func<Settings> get, Action<Settings> apply)
    {
        _get = get;
        _apply = apply;
        Title = Strings.SettingsTitle;
        Icon = AppMark();
#pragma warning disable WPF0001
        ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        var area = SystemParameters.WorkArea;
        Width = Math.Min(1120, area.Width);
        Height = Math.Min(738, area.Height);
        MinWidth = Math.Min(410, area.Width);
        MinHeight = Math.Min(330, area.Height);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        UseLayoutRounding = true;
        FontFamily = new FontFamily("Segoe UI Variable, Segoe UI");
        FontSize = 14;
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/TaskbarMonitor;component/src/SettingsControls.xaml", UriKind.Relative)
        });
        ApplyPalette();
        SourceInitialized += ObserveTheme;
        SetResourceReference(BackgroundProperty, "UiWindow");
        SetResourceReference(ForegroundProperty, "UiInk");

        var root = new StackPanel { Margin = new Thickness(28, 16, 28, 26) };
        root.Children.Add(Label(Strings.SettingsHeading, 32, FontWeights.SemiBold));
        root.Children.Add(BuildPreview());
        foreach (Element element in get().Elements)
        {
            _cards.Add(element.Sensor, BuildDevice(element.Sensor));
            _orderRows.Add(element.Sensor, BuildOrderRow(element.Sensor));
        }
        _devices.SizeChanged += (_, e) => { if (e.WidthChanged) ArrangeCards(_devices, 220); };

        var tabs = new TabControl { Style = StyleFor("SettingsTabs") };
        tabs.Items.Add(Tab(Strings.ElementsHeader, DeviceIcon.Readings, _devices));
        tabs.Items.Add(Tab(Strings.PlaceHeader, DeviceIcon.Placement, BuildPlacement()));
        tabs.Items.Add(Tab(Strings.LayoutTab, DeviceIcon.Layout, BuildLayout()));
        root.Children.Add(tabs);
        Content = new ScrollViewer
        {
            Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Activated += (_, _) => Sync();
        Sync();
    }

    /// <summary>Данные текущего компьютера, те же, что в панели и во всплывающей карточке.</summary>
    public void UpdateReadings(Sample sample, Theme theme)
    {
        Settings settings = _get();
        if (!ReferenceEquals(_shown, settings)) Sync();
        _preview.Update(settings, sample, theme);
        _example.Update(settings, sample, theme);
        Describe(Sensor.Cpu, sample.CpuName);
        Describe(Sensor.Ram, double.IsFinite(sample.RamTotalGb) ? Strings.InstalledRam(sample.RamTotalGb) : "");
        Describe(Sensor.Gpu, sample.GpuName);
    }

    void Describe(Sensor sensor, string name)
    {
        var label = _names[sensor];
        string value = string.IsNullOrWhiteSpace(name) ? Strings.NoDevice : name;
        if (label.Text == value) return;
        label.Text = value;
        label.ToolTip = value;
    }

    Border BuildPreview()
    {
        var heading = new DockPanel();
        var toggle = Switch(Strings.Rings, () => _get().Rings, v => Apply(_get() with { Rings = v }));
        DockPanel.SetDock(toggle, Dock.Right);
        heading.Children.Add(toggle);
        var title = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        title.Children.Add(MakeIcon(DeviceIcon.Preview, "UiMuted", 18, new Thickness(0, 0, 8, 0)));
        title.Children.Add(Label(Strings.Preview, 16, FontWeights.SemiBold));
        title.Children.Add(Muted(Strings.LiveReadings, new Thickness(12, 0, 6, 0)));
        heading.Children.Add(title);

        var surface = new Border
        {
            Height = 110, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 12, 0, 0),
            BorderThickness = new Thickness(1), Child = _preview, ClipToBounds = true
        };
        surface.SetResourceReference(Border.BorderBrushProperty, "UiLine");
        var content = new StackPanel();
        content.Children.Add(heading);
        content.Children.Add(surface);
        var card = Card(content, 16);
        card.Margin = new Thickness(0, 15, 0, 15);
        return card;
    }

    Border BuildDevice(Sensor sensor)
    {
        string name = sensor.ToString().ToUpperInvariant();
        string accent = sensor + "Accent";
        var body = new StackPanel();
        var head = new DockPanel { MinHeight = 52 };
        var show = Switch("", () => Device(sensor).Visible, value =>
            Change(sensor, element => element with { Visible = value }), accent);
        AutomationProperties.SetName(show, Strings.ShowSensor(name));
        _syncControls += () => show.IsEnabled = !Device(sensor).Visible || _get().Elements.Count(e => e.Visible) > 1;
        DockPanel.SetDock(show, Dock.Right);
        head.Children.Add(show);

        var image = new Border
        {
            Width = 36, Height = 36, CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 0, 10, 0),
            Child = MakeIcon(sensor switch { Sensor.Cpu => DeviceIcon.Cpu, Sensor.Ram => DeviceIcon.Ram, _ => DeviceIcon.Gpu }, accent, 23)
        };
        image.SetResourceReference(Border.BackgroundProperty, sensor + "Tint");
        head.Children.Add(image);
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        labels.Children.Add(Label(name, 19, FontWeights.SemiBold));
        var hardware = Muted(Strings.NoDevice);
        hardware.TextTrimming = TextTrimming.CharacterEllipsis;
        hardware.TextWrapping = TextWrapping.NoWrap;
        labels.Children.Add(hardware);
        _names[sensor] = hardware;
        head.Children.Add(labels);
        body.Children.Add(head);
        body.Children.Add(Divider());

        foreach (Metric metric in Settings.MetricsOf(sensor))
        {
            var check = new CheckBox { Content = Strings.Of(metric), Style = StyleFor("SettingsCheck") };
            AutomationProperties.SetName(check, name + " · " + Strings.Of(metric));
            check.SetResourceReference(BorderBrushProperty, accent);
            check.Click += (_, _) => Change(sensor, element => element with
            {
                Metrics = Settings.MetricsOf(sensor).Where(m => m == metric ? check.IsChecked == true : element.Metrics.Contains(m)).ToArray()
            });
            _syncControls += () =>
            {
                var current = Device(sensor);
                check.IsChecked = current.Metrics.Contains(metric);
                check.IsEnabled = current.Visible;
            };
            body.Children.Add(check);
        }
        return Card(body, 14);
    }

    StackPanel BuildPlacement()
    {
        var location = new DockPanel();
        var back = new Button { Content = Strings.BackToTray, Padding = new Thickness(12, 5, 12, 5) };
        back.Click += (_, _) => Apply(_get() with { Placement = Placement.Tray, Display = null });
        DockPanel.SetDock(back, Dock.Right);
        location.Children.Add(back);
        var place = Label("", 16, FontWeights.SemiBold);
        location.Children.Add(place);
        _syncControls += () =>
        {
            var placement = _get().Placement;
            place.Text = placement switch { Placement.Tray => Strings.PlaceTray, Placement.Taskbar => Strings.PlaceTaskbar, _ => Strings.PlaceScreen };
            back.IsEnabled = placement != Placement.Tray;
        };
        var summary = new StackPanel();
        summary.Children.Add(location);
        summary.Children.Add(Muted(Strings.PlaceHint, new Thickness(0, 6, 0, 0)));
        var page = new StackPanel();
        page.Children.Add(Card(summary, 15));

        CheckBox Option(PlacementExampleMode mode, string label, Func<bool> get, Func<bool, Settings> change) =>
            Switch(label, get, value => { _example.Mode = mode; Apply(change(value)); });
        var options = Section(Strings.OnTaskbar);
        options.Children.Add(Option(PlacementExampleMode.Snap, Strings.SnapToTaskbar, () => _get().SnapToTaskbar, v => _get() with { SnapToTaskbar = v }));
        options.Children.Add(Option(PlacementExampleMode.AutoHide, Strings.StayWhenTaskbarHides, () => _get().StayWhenTaskbarHides, v => _get() with { StayWhenTaskbarHides = v }));
        options.Children.Add(Divider());
        var desktop = Section(Strings.OnDesktop);
        desktop.Children.Add(Option(PlacementExampleMode.OnTop, Strings.OnTop, () => _get().OnTop, v => _get() with { OnTop = v }));
        desktop.Children.Add(Option(PlacementExampleMode.Fullscreen, Strings.HideInFullscreen, () => _get().HideInFullscreen, v => _get() with { HideInFullscreen = v }));
        options.Children.Add(desktop);
        var example = Section(Strings.BehaviorExample);
        example.Children.Add(_example);
        var behavior = TwoCards(options, example);
        behavior.Margin = new Thickness(0, 12, 0, 0);
        page.Children.Add(behavior);
        return page;
    }

    Grid BuildLayout()
    {
        var layout = Section(Strings.LookHeader);
        layout.Children.Add(Choice(Strings.ItemsFlow, () => _get().ItemsFlow, v => Apply(_get() with { ItemsFlow = v })));
        layout.Children.Add(Muted(Strings.ItemsFlowHint, new Thickness(0, 4, 0, 6)));
        layout.Children.Add(Choice(Strings.ValuesFlow, () => _get().ValuesFlow, v => Apply(_get() with { ValuesFlow = v })));
        layout.Children.Add(Divider());
        layout.Children.Add(Switch(Strings.Autostart, () => Autostart.Enabled, v => { Autostart.Enabled = v; Sync(); }));
        var order = Section(Strings.OrderHeader);
        order.Children.Add(_order);
        return TwoCards(layout, order);
    }

    DockPanel BuildOrderRow(Sensor sensor)
    {
        string name = sensor.ToString().ToUpperInvariant();
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        Button Arrow(string glyph, string direction, int step)
        {
            var button = new Button
            {
                Content = glyph, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                FontSize = 13, MinWidth = 34, Height = 30, Padding = new Thickness(2),
                Margin = new Thickness(4, 0, 0, 0), ToolTip = direction
            };
            AutomationProperties.SetName(button, $"{name} · {direction}");
            button.Click += (_, _) =>
            {
                var settings = _get();
                var elements = settings.Elements.ToArray();
                int index = Array.FindIndex(elements, e => e.Sensor == sensor);
                int target = index + step;
                if (target < 0 || target >= elements.Length) return;
                (elements[index], elements[target]) = (elements[target], elements[index]);
                Apply(settings with { Elements = elements });
            };
            _syncControls += () =>
            {
                var elements = _get().Elements;
                int at = Array.FindIndex(elements, e => e.Sensor == sensor) + step;
                button.IsEnabled = at >= 0 && at < elements.Length;
            };
            return button;
        }
        var arrows = new StackPanel { Orientation = Orientation.Horizontal };
        arrows.Children.Add(Arrow("\uE70E", Strings.MoveUp, -1));
        arrows.Children.Add(Arrow("\uE70D", Strings.MoveDown, 1));
        DockPanel.SetDock(arrows, Dock.Right);
        row.Children.Add(arrows);
        var label = Label(name, 15, FontWeights.SemiBold);
        label.SetResourceReference(TextBlock.ForegroundProperty, sensor + "Accent");
        row.Children.Add(label);
        return row;
    }

    void Sync()
    {
        var settings = _get();
        _syncing = true;
        try
        {
            if (_shown == null || !_shown.Elements.Select(e => e.Sensor).SequenceEqual(settings.Elements.Select(e => e.Sensor)))
            {
                _devices.Children.Clear();
                _order.Children.Clear();
                _order.RowDefinitions.Clear();
                foreach (Element element in settings.Elements)
                {
                    _devices.Children.Add(_cards[element.Sensor]);
                    var row = _orderRows[element.Sensor];
                    Grid.SetRow(row, _order.Children.Count);
                    _order.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    _order.Children.Add(row);
                }
                ArrangeCards(_devices, 220);
            }
            _shown = settings;
            _syncControls?.Invoke();
        }
        finally { _syncing = false; }
    }

    Element Device(Sensor sensor) => _get().Elements.First(e => e.Sensor == sensor);

    void Change(Sensor sensor, Func<Element, Element> transform)
    {
        var settings = _get();
        Apply(settings with { Elements = settings.Elements.Select(e => e.Sensor == sensor ? transform(e) : e).ToArray() });
    }

    void Apply(Settings settings)
    {
        _apply(settings);
        if (!ReferenceEquals(_shown, _get())) Sync();
    }

    CheckBox Switch(string label, Func<bool> get, Action<bool> set, string accent = "UiAccent")
    {
        var toggle = new CheckBox { Style = StyleFor("SettingsSwitch"), VerticalAlignment = VerticalAlignment.Center };
        if (label.Length > 0)
        {
            toggle.Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 10, 6) };
            AutomationProperties.SetName(toggle, label);
        }
        toggle.SetResourceReference(BorderBrushProperty, accent);
        toggle.Click += (_, _) => set(toggle.IsChecked == true);
        _syncControls += () => toggle.IsChecked = get();
        return toggle;
    }

    DockPanel Choice(string text, Func<Flow> get, Action<Flow> set)
    {
        var combo = new ComboBox { MinWidth = 132, ItemsSource = new[] { Strings.InRow, Strings.InColumn } };
        AutomationProperties.SetName(combo, text);
        combo.SelectionChanged += (_, _) => { if (!_syncing && combo.SelectedIndex >= 0) set((Flow)combo.SelectedIndex); };
        _syncControls += () => combo.SelectedIndex = (int)get();
        var row = new DockPanel { Margin = new Thickness(0, 5, 0, 5) };
        DockPanel.SetDock(combo, Dock.Right);
        row.Children.Add(combo);
        row.Children.Add(Label(text, 14, FontWeights.Normal));
        return row;
    }

    TabItem Tab(string title, DeviceIcon glyph, FrameworkElement content)
    {
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        header.Children.Add(MakeIcon(glyph, "UiMuted", 16, new Thickness(0, 0, 6, 0)));
        header.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        var item = new TabItem { Header = header, Content = content, Style = StyleFor("SettingsTab") };
        AutomationProperties.SetName(item, title);
        return item;
    }

    Style StyleFor(string key) => (Style)FindResource(key);
}
