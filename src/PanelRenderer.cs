using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using static TaskbarMonitor.Paint;

namespace TaskbarMonitor;

/// <summary>Панель у часов и на рабочем столе. Базовые размеры даны для 48 DIP при 100%.</summary>
internal sealed class PanelRenderer
{
    const double OuterPad = 11, ItemGap = 20, VerticalGap = 12, TextGap = 7;
    static readonly ConcurrentDictionary<double, char> WidestDigits = new();

    sealed record Run(FormattedText Ink, double Width, bool IsLabel = false);
    sealed record Block(Sensor Sensor, Color Accent, double Load, double Diameter, bool NumberInRing,
        DrawingGroup Captions, double Width, double Height);
    readonly record struct Arc(Sensor Sensor, Point Center, double Radius, Pen Pen);

    public Settings Settings { get; set; } = new();
    public static double[] Loads(Sample s) => [s.CpuLoad, s.RamLoad, s.GpuLoad];

    // При анимации меняются только дуги, текст и фон остаются в замороженном слое.
    object? _contentKey, _layerKey;
    Theme _contentTheme = Theme.Light;
    double _ramCapacity = 88.8, _vramCapacity = 88.8;
    Block[] _blocks = [];
    (Rect Bounds, Sensor Sensor)[] _hitRegions = [];
    Arc[] _arcs = [];
    DrawingGroup _layer = new();

    public Sensor? SensorAt(Point point)
    {
        foreach (var region in _hitRegions)
            if (region.Bounds.Contains(point)) return region.Sensor;
        return null;
    }

    public (int Width, int Height) Size(Sample s, double k, bool docked)
    {
        double u = k * 1.25;
        Prepare(s, _contentTheme, u, docked);
        bool column = !docked && Settings.ItemsFlow == Flow.Column;
        int gaps = Math.Max(0, _blocks.Length - 1);
        double width = column ? _blocks.Select(b => b.Width).DefaultIfEmpty().Max()
            : _blocks.Sum(b => b.Width) + gaps * ItemGap * u;
        double height = docked ? 48 * u : column ? _blocks.Sum(b => b.Height) + (gaps * VerticalGap + 12) * u
            : Math.Max(48 * u, _blocks.Select(b => b.Height).DefaultIfEmpty().Max() + 12 * u);
        return (Math.Max(1, (int)Math.Ceiling(width + 2 * OuterPad * u)), Math.Max(1, (int)Math.Ceiling(height)));
    }

    /// <param name="k">Как в API окна: высота панели задач в физических пикселях, делённая на 60.</param>
    public void Draw(DrawingContext dc, Sample s, double[] arcs, Theme t, double k, int w, int h, bool hover, bool docked)
    {
        if (w <= 0 || h <= 0 || k <= 0) return;
        var key = (s, t, k, w, h, hover, docked, Settings);
        if (!key.Equals(_layerKey))
        {
            double u = k * 1.25;
            Prepare(s, t, u, docked);
            _layer = MakeLayer(t, u, w, h, hover, !docked && Settings.ItemsFlow == Flow.Column);
            _layerKey = key;
        }
        dc.DrawDrawing(_layer);
        foreach (var arc in _arcs)
        {
            double load = arcs[(int)arc.Sensor];
            if (double.IsFinite(load) && load > 0) DrawArc(dc, arc, Math.Min(load, 100));
        }
    }

    void Prepare(Sample s, Theme t, double u, bool docked)
    {
        var key = (s, t, u, docked, Settings);
        if (key.Equals(_contentKey)) return;
        // Если драйвер временно перестал отвечать, сохраняем ширину для уже известного объёма памяти.
        if (double.IsFinite(s.RamTotalGb)) _ramCapacity = Math.Max(_ramCapacity, s.RamTotalGb);
        if (double.IsFinite(s.VramTotalGb)) _vramCapacity = Math.Max(_vramCapacity, s.VramTotalGb);
        _blocks = Settings.Elements.Where(e => e.Visible).Select(e => MakeBlock(e, s, t, u, docked)).ToArray();
        _contentTheme = t;
        _contentKey = key;
    }

    Block MakeBlock(Element element, Sample s, Theme t, double u, bool docked)
    {
        Sensor sensor = element.Sensor;
        Color accent = sensor switch { Sensor.Cpu => t.Cpu, Sensor.Ram => t.Ram, _ => t.Gpu };
        bool dial = Settings.Rings && element.Metrics.Contains(Metric.Load);
        double diameter = Settings.Rings ? (dial ? 36 : 24) * u : 0;
        var keys = Settings.MetricsOf(sensor).Where(m => element.Metrics.Contains(m) && !(dial && m == Metric.Load)).ToArray();
        bool stacked = Settings.ValuesFlow == Flow.Column;
        // На панели задач длинный столбик продолжается справа. На рабочем столе он растёт вниз.
        int perColumn = docked ? Math.Min(keys.Length, 3) : keys.Length;
        bool splitColumn = stacked && keys.Length > perColumn;
        double bodySize = stacked && docked && perColumn == 3 ? 10 : 13;
        int onTop = dial ? Math.Max(0, (keys.Length - 1) / 2) : Math.Max(1, keys.Length / 2);
        var readings = keys.Select((m, i) => Value(sensor, m, s, t, u,
            !stacked && !dial && i == 0 ? 18 : bodySize)).ToArray();
        string label = sensor.ToString().ToUpperInvariant();
        var labelInk = Text(label, 10.5 * u, accent, FontWeights.Bold);
        var name = new Run(labelInk, labelInk.Width, true);

        Run[][] rows;
        if (stacked)
        {
            Run[][] values = Enumerable.Range(0, perColumn).Select(i => splitColumn && i + perColumn < readings.Length
                ? new[] { readings[i], readings[i + perColumn] } : [readings[i]]).ToArray();
            rows = [[name], .. values];
        }
        else
        {
            int cut = Math.Min(onTop, readings.Length);
            Run[] first = [name, .. readings.Take(cut)];
            rows = cut == readings.Length ? [first] : [first, readings[cut..]];
        }

        double columnWidth = splitColumn ? readings.Take(perColumn).Max(r => r.Width) : 0;
        double Gap(Run a) => (a.IsLabel ? 6 : 9) * u;
        double XAfter(Run r, int index) => (splitColumn && index == 0 && !r.IsLabel ? columnWidth : r.Width) + Gap(r);
        double rowWidth(Run[] row) => row.Select((r, i) => i == row.Length - 1 ? r.Width : XAfter(r, i)).Sum();
        double rowGap = (stacked && docked ? 0 : 1) * u;
        double[] heights = rows.Select(row => row.Max(r => r.Ink.Baseline) + row.Max(r => r.Ink.Height - r.Ink.Baseline)).ToArray();
        double textHeight = heights.Sum() + rowGap * (rows.Length - 1);
        double fit = docked ? Math.Min(1, 44 * u / textHeight) : 1;
        double height = Math.Max(diameter, textHeight * fit);
        double textX = diameter > 0 ? diameter + TextGap * u : 0;

        var captions = new DrawingGroup();
        using (var dc = captions.Open())
        {
            dc.PushTransform(new TranslateTransform(textX, (height - textHeight * fit) / 2));
            dc.PushTransform(new ScaleTransform(fit, fit));
            double top = 0;
            var dot = Brush(WithAlpha(t.Dim, 150));
            for (int i = 0; i < rows.Length; i++)
            {
                Run[] row = rows[i];
                double x = 0, baseline = top + row.Max(r => r.Ink.Baseline);
                for (int j = 0; j < row.Length; j++)
                {
                    Run r = row[j];
                    AtBaseline(dc, r.Ink, x, baseline);
                    x += XAfter(r, j);
                    if (!stacked && !r.IsLabel && j < row.Length - 1)
                        dc.DrawEllipse(dot, null, new Point(x - Gap(r) / 2, baseline - 3.5 * u), .85 * u, .85 * u);
                }
                top += heights[i] + rowGap;
            }
            dc.Pop();
            dc.Pop();
        }
        captions.Freeze();
        return new(sensor, accent, LoadOf(sensor, s), diameter, dial, captions, textX + rows.Max(rowWidth) * fit, height);
    }

    static double LoadOf(Sensor sensor, Sample s) => sensor switch
    {
        Sensor.Cpu => s.CpuLoad, Sensor.Ram => s.RamLoad, _ => s.GpuLoad
    };

    Run Value(Sensor sensor, Metric metric, Sample s, Theme t, double u, double font)
    {
        bool ru = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
        string gb = ru ? "ГБ" : "GB", watt = ru ? "Вт" : "W";
        (double value, string format, double reserve, string suffix) = (sensor, metric) switch
        {
            (_, Metric.Load) => (LoadOf(sensor, s), "0", 100, "%"),
            (Sensor.Cpu, Metric.Clock) => (s.CpuGhz, "0.00", 8.88, ru ? "ГГц" : "GHz"),
            (Sensor.Gpu, Metric.Clock) => (s.GpuMhz, "0", 8888, ru ? "МГц" : "MHz"),
            (Sensor.Cpu, Metric.Temperature) => (s.CpuTemp, "0", 100, "°C"),
            (Sensor.Gpu, Metric.Temperature) => (s.GpuTemp, "0", 100, "°C"),
            (Sensor.Cpu, Metric.Power) => (s.CpuWatts, "0", 888, watt),
            (Sensor.Gpu, Metric.Power) => (s.GpuWatts, "0", 888, watt),
            (Sensor.Ram, Metric.Used) => (s.RamUsedGb, "0.0", _ramCapacity, gb),
            (Sensor.Ram, Metric.Free) => (s.RamTotalGb - s.RamUsedGb, "0.0", _ramCapacity, gb + (ru ? " своб." : " free")),
            (Sensor.Gpu, Metric.Vram) => (s.VramUsedGb, "0.0", _vramCapacity, gb),
            _ => (s.GpuFan, "0", 100, ru ? "% вент." : "% fan")
        };
        double unitSize = Math.Min(font, font >= 16 ? 11 : 10) * u;
        FormattedText Rich(string digits, bool hasUnit)
        {
            string unit = hasUnit ? (suffix.StartsWith('%') || suffix.StartsWith('°') ? "" : " ") + suffix : "";
            var text = Text(digits + unit, font * u, t.Ink, FontWeights.SemiBold);
            if (unit.Length > 0)
            {
                text.SetFontSize(unitSize, digits.Length, unit.Length);
                text.SetFontWeight(FontWeights.Medium, digits.Length, unit.Length);
                text.SetForegroundBrush(Brush(t.Dim), digits.Length, unit.Length);
            }
            return text;
        }
        var actual = Rich(Format(value, format), double.IsFinite(value));
        // Hinting can make two digits a pixel apart in width at a fractional monitor scale.
        char widestDigit = WidestDigits.GetOrAdd(font * u, size =>
            "0123456789".MaxBy(c => Text(c.ToString(), size, Colors.White, FontWeights.SemiBold).Width));
        string reserved = new(Format(reserve, format).Select(c => char.IsDigit(c) ? widestDigit : c).ToArray());
        double width = Rich(reserved, true).Width;
        return new(actual, Math.Max(width, actual.Width));
    }

    DrawingGroup MakeLayer(Theme t, double u, int w, int h, bool hover, bool column)
    {
        var layer = new DrawingGroup();
        var arcs = new List<Arc>(_blocks.Length);
        using (var dc = layer.Open())
        {
            dc.DrawRectangle(Brush(Color.FromArgb(1, 0, 0, 0)), null, new Rect(0, 0, w, h));
            if (hover)
            {
                double inset = Math.Min(3 * u, (h - 1) / 2.0);
                dc.DrawRoundedRectangle(Brush(t.Hover), new Pen(Brush(t.HoverBorder), 1),
                    new Rect(.5, inset + .5, w - 1, h - 2 * inset - 1), 5 * u, 5 * u);
            }
            double x = OuterPad * u, y = 6 * u, start = 0;
            _hitRegions = new (Rect, Sensor)[_blocks.Length];
            var divider = new Pen(Brush(t.Divider), Math.Max(1, u));
            for (int i = 0; i < _blocks.Length; i++)
            {
                Block b = _blocks[i];
                double top = column ? y : (h - b.Height) / 2;
                bool last = i == _blocks.Length - 1;
                double end = column
                    ? (last ? h : top + b.Height + VerticalGap * u / 2)
                    : (last ? w : x + b.Width + ItemGap * u / 2);
                _hitRegions[i] = (column ? new Rect(0, start, w, end - start) : new Rect(start, 0, end - start, h), b.Sensor);
                start = end;
                double centerY = top + b.Height / 2;
                if (i > 0)
                {
                    if (column)
                    {
                        double dy = y - VerticalGap * u / 2;
                        dc.DrawLine(divider, new Point(x, dy), new Point(w - OuterPad * u, dy));
                    }
                    else
                    {
                        double dx = x - ItemGap * u / 2;
                        dc.DrawLine(divider, new Point(dx, centerY - 12.5 * u), new Point(dx, centerY + 12.5 * u));
                    }
                }
                dc.PushTransform(new TranslateTransform(x, top));
                dc.DrawDrawing(b.Captions);
                dc.Pop();
                if (b.Diameter > 0)
                {
                    var center = new Point(x + b.Diameter / 2, centerY);
                    double stroke = b.Diameter * 2.7 / 36, radius = b.Diameter * 16 / 36;
                    dc.DrawEllipse(null, new Pen(Brush(WithAlpha(b.Accent, t.TrackAlpha)), stroke), center, radius, radius);
                    if (double.IsFinite(b.Load))
                    {
                        var pen = new Pen(Brush(b.Accent), stroke);
                        pen.Freeze();
                        arcs.Add(new(b.Sensor, center, radius, pen));
                    }
                    if (b.NumberInRing || !double.IsFinite(b.Load))
                    {
                        string digits = double.IsFinite(b.Load) ? Format(Math.Clamp(b.Load, 0, 100), "0") : "—";
                        var value = Text(digits, (digits.Length > 2 ? 11.5 : 13.5) * u, t.Ink, FontWeights.SemiBold);
                        CenterInk(dc, value, center);
                    }
                }
                if (column) y += b.Height + VerticalGap * u;
                else x += b.Width + ItemGap * u;
            }
        }
        layer.Freeze();
        _arcs = arcs.ToArray();
        return layer;
    }

    static void DrawArc(DrawingContext dc, Arc arc, double percent)
    {
        if (percent >= 100) { dc.DrawEllipse(null, arc.Pen, arc.Center, arc.Radius, arc.Radius); return; }
        double angle = percent * Math.Tau / 100;
        var c = arc.Center;
        double r = arc.Radius;
        var curve = new StreamGeometry();
        using (var ctx = curve.Open())
        {
            ctx.BeginFigure(new Point(c.X, c.Y - r), false, false);
            ctx.ArcTo(new Point(c.X + r * Math.Sin(angle), c.Y - r * Math.Cos(angle)),
                new Size(r, r), 0, angle > Math.PI, SweepDirection.Clockwise, true, false);
        }
        curve.Freeze();
        dc.DrawGeometry(null, arc.Pen, curve);
    }
}
