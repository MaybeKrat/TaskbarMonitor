using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static TaskbarMonitor.Paint;

namespace TaskbarMonitor;

/// <summary>Все три устройства и их показания в одной карточке. Размеры в DIP; k=0,8 при 100%.</summary>
internal sealed class DetailsRenderer
{
    const double Width = 352, Height = 374, Radius = 11;
    const double RowLeft = 8, RowsTop = 46, RowHeight = 90, RowGap = 3, ExtraGpuHeight = 43;
    static readonly Sensor[] Sensors = [Sensor.Cpu, Sensor.Ram, Sensor.Gpu];
    static readonly FontFamily Mono = new("Consolas");
    static bool Russian => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
    static string Gb => Russian ? "ГБ" : "GB";
    static string Watts => Russian ? "Вт" : "W";
    static string Ghz => Russian ? "ГГц" : "GHz";
    static string Mhz => Russian ? "МГц" : "MHz";

    readonly record struct Reading(string Label, string Value, Color? Color = null);

    public (int Width, int Height) Size(Sample s, double k)
    {
        double u = 1.25 * k;
        int shadow = (int)Math.Round(CardShadow * k);
        return ((int)Math.Ceiling(Width * u) + 2 * shadow, (int)Math.Ceiling(Height * u) + 2 * shadow);
    }

    public Rect RowBounds(Sensor sensor, double k)
    {
        double u = 1.25 * k, shadow = Math.Round(CardShadow * k);
        double top = RowsTop + (int)sensor * (RowHeight + RowGap);
        double height = RowHeight + (sensor == Sensor.Gpu ? ExtraGpuHeight : 0);
        return new Rect(shadow + RowLeft * u, shadow + top * u, (Width - 2 * RowLeft) * u, height * u);
    }

    public Sensor? HitTest(Point local, double k)
    {
        foreach (var sensor in Sensors)
        {
            var row = RowBounds(sensor, k);
            if (local.X >= row.Left && local.X < row.Right && local.Y >= row.Top && local.Y < row.Bottom)
                return sensor;
        }
        return null;
    }

    /// <summary>Поверхность окна без тени и прозрачных внешних углов.</summary>
    public bool Contains(Point local, double k)
    {
        if (k <= 0) return false;
        double u = 1.25 * k, shadow = Math.Round(CardShadow * k);
        double x = (local.X - shadow) / u, y = (local.Y - shadow) / u;
        if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
        double dx = x - Math.Clamp(x, Radius, Width - Radius);
        double dy = y - Math.Clamp(y, Radius, Height - Radius);
        return dx * dx + dy * dy <= Radius * Radius;
    }

    public void Draw(DrawingContext dc, Sample s, Theme t, double k, int w, int h,
        Sensor selected = Sensor.Cpu, bool rings = true, Sensor? hovered = null)
    {
        if (k <= 0 || w <= 0 || h <= 0) return;
        double u = 1.25 * k, shadow = Math.Round(CardShadow * k);
        bool light = t == Theme.Light;
        dc.PushTransform(new TranslateTransform(shadow, shadow));
        var body = new Rect(0, 0, Width * u, Height * u);
        double radius = Radius * u, offset = 2 * u;
        int layers = Math.Max(1, (int)Math.Floor(shadow - offset));
        var shadowBrush = Brush(Color.FromArgb((byte)Math.Max(1, t.ShadowAlpha / layers), 0, 0, 0));
        for (int i = layers; i > 0; i--)
            dc.DrawRoundedRectangle(shadowBrush, null, new Rect(-i, offset - i, body.Width + 2 * i, body.Height + 2 * i), radius + i, radius + i);

        var background = new LinearGradientBrush(light ? Rgb(0xFFFFFD) : Rgb(0x23272A),
            light ? Rgb(0xF8FAF6) : Rgb(0x191D20), 45);
        dc.DrawRoundedRectangle(background, null, body, radius, radius);
        dc.PushClip(new RectangleGeometry(body, radius, radius));
        var divider = new Pen(Brush(t.Divider), u);
        dc.DrawLine(divider, new Point(u, 42.5 * u), new Point((Width - 1) * u, 42.5 * u));
        DrawText(dc, Russian ? "Монитор ресурсов" : "Resource monitor", 15, t.Ink, FontWeights.Bold, 16, 29, u);
        var live = Text("LIVE", 9 * u, t.Dim, FontWeights.SemiBold);
        live.SetFontFamily(Mono);
        double liveX = (Width - 16) * u - live.Width;
        dc.DrawEllipse(Brush(t.Cpu), null, new Point(liveX - 8.5 * u, 23.5 * u), 2.5 * u, 2.5 * u);
        AtBaseline(dc, live, liveX, 26.5 * u);

        foreach (var sensor in Sensors)
        {
            var row = RowBounds(sensor, k);
            row.Offset(-shadow, -shadow);
            double top = row.Top / u;
            Color accent = sensor switch { Sensor.Cpu => t.Cpu, Sensor.Ram => t.Ram, _ => t.Gpu };
            if (sensor == selected || sensor == hovered)
            {
                bool active = sensor == selected;
                var fill = light ? WithAlpha(accent, (byte)(active ? 19 : 12)) : Argb(active ? 0x0BFFFFFFu : 0x0DFFFFFFu);
                var edge = active ? new Pen(Brush(light ? WithAlpha(accent, 72) : Argb(0x1BFFFFFF)), u) : null;
                dc.DrawRoundedRectangle(Brush(fill), edge, row, 5 * u, 5 * u);
            }
            if (sensor != Sensor.Cpu)
                dc.DrawLine(divider, new Point(18 * u, (top - 1.5) * u), new Point((Width - 18) * u, (top - 1.5) * u));

            dc.DrawRoundedRectangle(Brush(accent), null, new Rect(18 * u, (top + 12) * u, 5 * u, 5 * u), u, u);
            var name = Text(sensor.ToString().ToUpperInvariant(), 12 * u, accent, FontWeights.SemiBold);
            name.SetFontFamily(Mono);
            AtBaseline(dc, name, 29 * u, (top + 19) * u);
            string device = sensor switch
            {
                Sensor.Cpu => string.IsNullOrWhiteSpace(s.CpuName) ? (Russian ? "Процессор" : "Processor") : s.CpuName,
                Sensor.Ram => Russian ? "Оперативная память" : "System memory",
                _ => string.IsNullOrWhiteSpace(s.GpuName) ? (Russian ? "Видеокарта" : "Graphics card") : s.GpuName
            };
            DrawText(dc, device, 13, t.Ink, FontWeights.SemiBold, 18, top + 37, u, Width - 84);
            double load = sensor switch { Sensor.Cpu => s.CpuLoad, Sensor.Ram => s.RamLoad, _ => s.GpuLoad };
            DrawLoad(dc, new Point((Width - 36) * u, (top + 25) * u), load, accent, t, u, rings);
            DrawDetails(dc, s, t, sensor, top, u, divider);
        }

        dc.Pop();
        var outline = new Rect(.5 * u, .5 * u, (Width - 1) * u, (Height - 1) * u);
        dc.DrawRoundedRectangle(null, new Pen(Brush(t.SurfaceBorder), u), outline, radius, radius);
        dc.Pop();
    }

    static void DrawLoad(DrawingContext dc, Point center, double value, Color accent, Theme t, double u, bool rings)
    {
        bool available = double.IsFinite(value);
        double load = available ? Math.Clamp(value, 0, 100) : 0;
        string number = available ? Format(load, "0") : "—";
        if (!rings)
        {
            var text = Text(available ? number + "%" : number, 27 * u, t.Ink, FontWeights.SemiBold);
            if (available)
            {
                text.SetFontSize(13 * u, number.Length, 1);
                text.SetForegroundBrush(Brush(t.Dim), number.Length, 1);
            }
            AtBaseline(dc, text, center.X + 18 * u - text.Width, center.Y + 9 * u);
            return;
        }
        double r = 16.5 * u;
        var track = new Pen(Brush(WithAlpha(accent, t.TrackAlpha)), 3 * u);
        dc.DrawEllipse(null, track, center, r, r);
        var pen = new Pen(Brush(accent), 3 * u);
        if (load == 100) dc.DrawEllipse(null, pen, center, r, r);
        else if (load > 0)
        {
            double angle = Math.Tau * load / 100;
            var curve = new StreamGeometry();
            using (var ctx = curve.Open())
            {
                ctx.BeginFigure(new Point(center.X, center.Y - r), false, false);
                ctx.ArcTo(new Point(center.X + r * Math.Sin(angle), center.Y - r * Math.Cos(angle)),
                    new Size(r, r), 0, angle > Math.PI, SweepDirection.Clockwise, true, false);
            }
            dc.DrawGeometry(null, pen, curve);
        }
        CenterInk(dc, Text(number, (number.Length == 3 ? 13 : 15) * u, t.Ink, FontWeights.Bold), center);
    }

    static void DrawDetails(DrawingContext dc, Sample s, Theme t, Sensor sensor, double top, double u, Pen divider)
    {
        string power = Russian ? "Мощность" : "Power";
        Reading[] fields = sensor switch
        {
            Sensor.Cpu => [new(Strings.Clock, Format(s.CpuGhz, "0.00", Ghz)),
                new(Strings.Temperature, Format(s.CpuTemp, "0", "°C"), t.Temperature(s.CpuTemp)),
                new(power, Format(s.CpuWatts, "0", Watts))],
            Sensor.Ram => [new(Strings.Used, Format(s.RamUsedGb, "0.0", Gb)),
                new(Strings.Free, Format(s.RamTotalGb - s.RamUsedGb, "0.0", Gb)),
                new(Russian ? "Всего" : "Total", Format(s.RamTotalGb, "0.##", Gb))],
            _ => [new(Strings.Vram, VideoMemory(s)), new(Strings.Clock, Format(s.GpuMhz, "0", Mhz)),
                new(power, Format(s.GpuWatts, "0", Watts)), new(Strings.Temperature, Format(s.GpuTemp, "0", "°C"), t.Temperature(s.GpuTemp)),
                new(Strings.Fans, Percent(s.GpuFan)), new(Russian ? "Лимит мощности" : "Power limit", Format(s.GpuWattsLimit, "0", Watts))]
        };
        const double cell = (Width - 36) / 3;
        for (int i = 0; i < fields.Length; i++)
        {
            int column = i % 3;
            double x = 18 + cell * column, y = top + 48 + 40 * (i / 3);
            double inset = column == 0 ? 0 : 10;
            if (column > 0) dc.DrawLine(divider, new Point(x * u, y * u), new Point(x * u, (y + 29) * u));
            DrawText(dc, fields[i].Label, 10.5, t.Dim, FontWeights.Normal, x + inset, y + 10, u, cell - inset - 2);
            DrawText(dc, fields[i].Value, 13, fields[i].Color ?? t.Ink, FontWeights.SemiBold, x + inset, y + 28, u, cell - inset - 2);
        }
    }

    static string VideoMemory(Sample s) =>
        !double.IsFinite(s.VramUsedGb) && !double.IsFinite(s.VramTotalGb) ? "—"
        : Format(s.VramUsedGb, "0.0") + " / " + Format(s.VramTotalGb, "0.#") + " " + Gb;

    static void DrawText(DrawingContext dc, string value, double size, Color ink, FontWeight weight,
        double x, double baseline, double u, double maxWidth = 0)
    {
        var text = Text(value, size * u, ink, weight);
        if (maxWidth > 0)
        {
            text.MaxTextWidth = maxWidth * u;
            text.MaxLineCount = 1;
            text.Trimming = TextTrimming.CharacterEllipsis;
        }
        AtBaseline(dc, text, x * u, baseline * u);
    }
}
