using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace TaskbarMonitor;

internal sealed partial class SettingsWindow
{
    enum DeviceIcon { Cpu, Ram, Gpu, Preview, Readings, Placement, Layout }

    static DrawingImage AppMark()
    {
        var artwork = new DrawingGroup();
        using (var dc = artwork.Open())
        {
            dc.DrawRoundedRectangle(Paint.Brush(Paint.Rgb(0xB9E88A)), null, new Rect(0, 0, 30, 30), 7, 7);
            var pulse = new Pen(Paint.Brush(Paint.Rgb(0x1B271B)), 2.1) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawGeometry(null, pulse, Geometry.Parse("M3.5,16 H8.5 L11.5,7 15.6,22 18.8,11 21.2,16 H26.5"));
        }
        var icon = new DrawingImage(artwork);
        icon.Freeze();
        return icon;
    }

    void ObserveTheme(object? sender, EventArgs e)
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        source?.AddHook((IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled) =>
        {
            // WM_SETTINGCHANGE / WM_THEMECHANGED / WM_SYSCOLORCHANGE
            if (message is 0x001A or 0x031A or 0x0015)
                Dispatcher.BeginInvoke(new Action(ApplyPalette));
            return IntPtr.Zero;
        });
    }

    void ApplyPalette()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        bool light = key?.GetValue("AppsUseLightTheme") is not 0;
        bool contrast = SystemParameters.HighContrast;
        Theme palette = light ? Theme.Light : Theme.Dark;
        void Set(string resource, Color value)
        {
            var brush = new SolidColorBrush(value);
            brush.Freeze();
            Resources[resource] = brush;
        }
        void Surface(string resource, int day, int night, Color accessible) =>
            Set(resource, contrast ? accessible : Paint.Rgb(light ? day : night));
        Surface("UiWindow", 0xf6f7f3, 0x202425, SystemColors.WindowColor);
        Surface("UiDesktop", 0xd5e1d5, 0x19302c, SystemColors.DesktopColor);
        Surface("UiCard", 0xffffff, 0x282d2e, SystemColors.WindowColor);
        Surface("UiHover", 0xedf2eb, 0x313738, SystemColors.ControlColor);
        Surface("UiInk", 0x202922, 0xf0f3f0, SystemColors.WindowTextColor);
        Surface("UiMuted", 0x526055, 0xb6bfbb, SystemColors.WindowTextColor);
        Surface("UiLine", 0xc9d2c8, 0x3c4444, SystemColors.WindowTextColor);
        Surface("UiAccent", 0x4c732d, 0xb6e989, SystemColors.HighlightColor);
        Surface("UiOnAccent", 0xffffff, 0x172219, SystemColors.HighlightTextColor);
        void Accent(Sensor sensor, Color color)
        {
            Set(sensor + "Accent", contrast ? SystemColors.HighlightColor : color);
            Set(sensor + "Tint", contrast ? SystemColors.WindowColor : Color.FromArgb(22, color.R, color.G, color.B));
        }
        Accent(Sensor.Cpu, palette.Cpu);
        Accent(Sensor.Ram, palette.Ram);
        Accent(Sensor.Gpu, palette.Gpu);
    }

    static TextBlock Label(string text, double size, FontWeight weight) => new()
    {
        Text = text, FontSize = size, FontWeight = weight,
        VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
    };

    static TextBlock Muted(string text, Thickness margin = default)
    {
        var label = Label(text, 12, FontWeights.Normal);
        label.Margin = margin;
        label.SetResourceReference(TextBlock.ForegroundProperty, "UiMuted");
        return label;
    }

    static StackPanel Section(string title)
    {
        var panel = new StackPanel();
        var header = Label(title, 16, FontWeights.SemiBold);
        header.Margin = new Thickness(0, 0, 0, 9);
        panel.Children.Add(header);
        return panel;
    }

    static Border Divider()
    {
        var line = new Border { Height = 1, Margin = new Thickness(0, 9, 0, 9) };
        line.SetResourceReference(Border.BackgroundProperty, "UiLine");
        return line;
    }

    static Border Card(UIElement content, int padding)
    {
        var card = new Border
        {
            Child = content, Padding = new Thickness(padding), CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1)
        };
        card.SetResourceReference(Border.BackgroundProperty, "UiCard");
        card.SetResourceReference(Border.BorderBrushProperty, "UiLine");
        return card;
    }

    static Grid TwoCards(UIElement left, UIElement right)
    {
        var grid = new Grid();
        grid.Children.Add(Card(left, 16));
        grid.Children.Add(Card(right, 16));
        grid.SizeChanged += (_, e) => { if (e.WidthChanged) ArrangeCards(grid, 290); };
        ArrangeCards(grid, 290);
        return grid;
    }

    // На узком экране карточки занимают всю ширину и идут в порядке датчиков.
    static void ArrangeCards(Grid grid, double minWidth)
    {
        int count = grid.Children.Count;
        if (count == 0) return;
        int columns = grid.ActualWidth > 0 && grid.ActualWidth < (minWidth + 12) * count - 12 ? 1 : count;
        int rows = (count + columns - 1) / columns;
        if (grid.ColumnDefinitions.Count != columns)
        {
            grid.ColumnDefinitions.Clear();
            for (int i = 0; i < columns; i++) grid.ColumnDefinitions.Add(new ColumnDefinition());
        }
        if (grid.RowDefinitions.Count != rows)
        {
            grid.RowDefinitions.Clear();
            for (int i = 0; i < rows; i++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }
        for (int i = 0; i < count; i++)
        {
            var child = (FrameworkElement)grid.Children[i];
            Grid.SetRow(child, i / columns);
            Grid.SetColumn(child, i % columns);
            child.Margin = new Thickness(0, 0, i % columns != columns - 1 ? 12 : 0, i / columns < rows - 1 ? 12 : 0);
        }
    }

    static Viewbox MakeIcon(DeviceIcon icon, string color, int size, Thickness margin = default)
    {
        string data = icon switch
        {
            DeviceIcon.Cpu => "M5,5 H19 V19 H5 Z M8.5,8.5 H15.5 V15.5 H8.5 Z M8,2 V5 M12,2 V5 M16,2 V5 M8,19 V22 M12,19 V22 M16,19 V22 M2,8 H5 M2,12 H5 M2,16 H5 M19,8 H22 M19,12 H22 M19,16 H22",
            DeviceIcon.Ram => "M2,6 H22 V17 H2 Z M5,17 V20 M8,17 V20 M11,17 V20 M14,17 V20 M17,17 V20 M20,17 V20 M5,9 H8 V14 H5 Z M10.5,9 H13.5 V14 H10.5 Z M16,9 H19 V14 H16 Z",
            DeviceIcon.Gpu => "M2,4.5 H4.5 V18 H2 M4.5,7 H22 V17 H4.5 M8.5,17 V19 H13.5 V17 M12.7,12 A3,3 0 1 0 18.7,12 A3,3 0 1 0 12.7,12 M7.5,10 H10 M7.5,14 H10",
            DeviceIcon.Preview => "M3,5 H21 V17 H3 Z M12,17 V21 M8,21 H16",
            DeviceIcon.Readings => "M3,7 H6 M10,7 H21 M3,17 H13 M17,17 H21 M6,7 A2,2 0 1 0 10,7 A2,2 0 1 0 6,7 M13,17 A2,2 0 1 0 17,17 A2,2 0 1 0 13,17",
            DeviceIcon.Placement => "M3,4 H21 V19 H3 Z M3,14 H21 M16,17 H18",
            _ => "M3,4 H21 V20 H3 Z M3,9 H21 M10,9 V20"
        };
        var shape = new Path
        {
            Data = Geometry.Parse(data), StrokeThickness = 1.65,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
        };
        shape.SetResourceReference(Shape.StrokeProperty, color);
        var canvas = new Canvas { Width = 24, Height = 24 };
        canvas.Children.Add(shape);
        return new Viewbox { Child = canvas, Width = size, Height = size, Margin = margin, VerticalAlignment = VerticalAlignment.Center };
    }
}
