using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace TaskbarMonitor;

internal enum PanelMenuCommand { Settings, TaskManager, OnTop, Tray, Autostart, Exit }

internal static class PanelMenu
{
    static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    public static ContextMenu Create(Theme theme, Settings settings, bool autostart, Action<PanelMenuCommand> execute)
    {
        var menu = new ContextMenu();
        AutomationProperties.SetName(menu, "TaskbarMonitor");
        if (!SystemParameters.HighContrast)
        {
            menu.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/TaskbarMonitor;component/src/PanelMenu.xaml", UriKind.Relative)
            });
            menu.Resources["MenuInk"] = Paint.Brush(theme.Ink);
            menu.Resources["MenuSurface"] = Paint.Brush(theme.Surface);
            menu.Resources["MenuEdge"] = Paint.Brush(theme.SurfaceBorder);
            menu.Resources["MenuRule"] = Paint.Brush(theme.Divider);
            menu.Resources["MenuAccent"] = Paint.Brush(theme.Cpu);
            menu.Resources["MenuHighlight"] = Paint.Brush(Paint.WithAlpha(theme.Ink, 20));
            menu.Style = (Style)menu.FindResource("PanelMenuSurface");
            menu.FontSize = Math.Max(13, SystemFonts.MenuFontSize);
        }

        void Add(PanelMenuCommand command, string label, string glyph, bool? check = null)
        {
            var item = new MenuItem
            {
                Header = label,
                Icon = new TextBlock { Text = glyph, FontFamily = Icons, FontSize = 16 },
                IsCheckable = check.HasValue,
                IsChecked = check == true
            };
            AutomationProperties.SetName(item, label);
            item.Click += (_, _) => execute(command);
            menu.Items.Add(item);
        }

        Add(PanelMenuCommand.Settings, Strings.SettingsMenu, "\uE713");
        Add(PanelMenuCommand.TaskManager, Strings.TaskManager, "\uE9D9");
        menu.Items.Add(new Separator());
        if (settings.Placement == Placement.Screen)
            Add(PanelMenuCommand.OnTop, settings.OnTop ? Strings.Unpin : Strings.Pin, settings.OnTop ? "\uE77A" : "\uE718");
        if (settings.Placement != Placement.Tray)
            Add(PanelMenuCommand.Tray, Strings.BackToTray, "\uE8B4");
        Add(PanelMenuCommand.Autostart, Strings.Autostart, "\uE768", autostart);
        menu.Items.Add(new Separator());
        Add(PanelMenuCommand.Exit, Strings.Exit, "\uE8BB");
        return menu;
    }
}
