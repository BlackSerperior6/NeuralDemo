using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using NeuralDemo.Core;

namespace NeuralDemo.Desktop.Views;

public sealed class LeechCanvas : Control
{
    public const int HistoryLength = 160;

    private static readonly IBrush BodyCalm = new SolidColorBrush(Color.FromRgb(110, 90, 80));
    private static readonly IBrush BodySpasm = new SolidColorBrush(Color.FromRgb(200, 70, 50));
    private static readonly IBrush SeizureBack = new SolidColorBrush(Color.FromArgb(40, 220, 50, 47));
    private static readonly IPen ExcitePen = new Pen(new SolidColorBrush(Color.FromRgb(230, 80, 60)), 2);
    private static readonly IPen InhibitPen = new Pen(new SolidColorBrush(Color.FromRgb(50, 110, 220)), 2);
    private static readonly IPen ActivityPen = new Pen(new SolidColorBrush(Color.FromRgb(200, 70, 50)), 2);
    private static readonly IPen ThresholdPen = new Pen(new SolidColorBrush(Color.FromRgb(220, 50, 47)), 1, new DashStyle(new double[] { 4, 4 }, 0));

    private readonly List<LeechStepResult> _history = new();

    public LeechNetwork? Network { get; set; }

    public void Add(LeechStepResult result)
    {
        _history.Add(result);
        if (_history.Count > HistoryLength)
        {
            _history.RemoveAt(0);
        }
        InvalidateVisual();
    }

    public void Clear()
    {
        _history.Clear();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        context.DrawRectangle(Draw.Background, null, bounds);
        var last = _history.Count > 0 ? _history[^1] : null;

        if (last?.Seizure == true)
        {
            context.DrawRectangle(SeizureBack, null, bounds);
        }

        Draw.Text(context, "Пиявка из 4 сегментов: в каждом возбуждающий (E) и тормозной (I) нейрон", new Point(14, 10), 15, null, true);

        double width = bounds.Width - 28;
        double bodyTop = 46;
        double bodyHeight = Math.Max(70, bounds.Height * 0.16);
        DrawBody(context, new Rect(14, bodyTop, width, bodyHeight), last);

        double neuronsTop = bodyTop + bodyHeight + 18;
        double neuronsHeight = 92;
        DrawNeurons(context, new Rect(14, neuronsTop, width, neuronsHeight), last);

        double rasterTop = neuronsTop + neuronsHeight + 16;
        double rasterHeight = Math.Max(120, bounds.Height * 0.24);
        DrawRaster(context, new Rect(14, rasterTop, width, rasterHeight));

        double activityTop = rasterTop + rasterHeight + 26;
        double activityHeight = Math.Max(60, bounds.Height - activityTop - 70);
        DrawActivity(context, new Rect(14, activityTop, width, activityHeight));

        double statusY = activityTop + activityHeight + 10;
        if (last != null)
        {
            string status = last.Seizure ? "ПРИПАДОК: сеть перевозбуждена" : "Норма: спазмы одиночные, волна затухает";
            Draw.Text(context, status, new Point(14, statusY), 16, last.Seizure ? Draw.Bad : Draw.Good, true);
        }
        if (Network != null)
        {
            double seizureShare = Network.Ticks == 0 ? 0 : (double)Network.SeizureTicks / Network.Ticks;
            Draw.Text(context,
                $"Шагов: {Network.Ticks}    Спазмов: {Network.Spasms}    Шагов в припадке: {Network.SeizureTicks} ({seizureShare:P0})    Торможение: {(Network.InhibitionEnabled ? "вкл" : "выкл")}",
                new Point(14, statusY + 26), 12);
        }
    }

    private static void DrawBody(DrawingContext context, Rect area, LeechStepResult? last)
    {
        double segmentWidth = area.Width / LeechNetwork.Segments;
        double x = area.X;
        for (int i = 0; i < LeechNetwork.Segments; i++)
        {
            double contraction = last?.Contraction[i] ?? 0;
            double w = segmentWidth * (1 - 0.35 * contraction);
            double h = area.Height * (0.6 + 0.4 * contraction);
            var rect = new Rect(x + (segmentWidth - w) / 2, area.Center.Y - h / 2, w, h);
            var fill = contraction > 0.05 ? Blend(contraction) : BodyCalm;
            context.DrawRectangle(fill, Draw.Outline, rect, h / 2, h / 2);
            Draw.CenteredText(context, $"Сегмент {i + 1}", rect.Center, 13, Brushes.White, true);
            if (i == 0)
            {
                context.DrawEllipse(Brushes.White, null, new Point(rect.X + h * 0.35, rect.Y + h * 0.3), 3, 3);
            }
            x += segmentWidth;
        }
    }

    private static IBrush Blend(double t)
    {
        var a = Color.FromRgb(110, 90, 80);
        var b = Color.FromRgb(220, 60, 40);
        byte Mix(byte p, byte q) => (byte)(p + (q - p) * Math.Clamp(t, 0, 1));
        return new SolidColorBrush(Color.FromRgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B)));
    }

    private static void DrawNeurons(DrawingContext context, Rect area, LeechStepResult? last)
    {
        double segmentWidth = area.Width / LeechNetwork.Segments;
        var excitatory = new Point[LeechNetwork.Segments];
        var inhibitory = new Point[LeechNetwork.Segments];
        for (int i = 0; i < LeechNetwork.Segments; i++)
        {
            double cx = area.X + segmentWidth * (i + 0.5);
            excitatory[i] = new Point(cx - 30, area.Y + 22);
            inhibitory[i] = new Point(cx + 30, area.Y + 66);
        }

        for (int i = 0; i < LeechNetwork.Segments; i++)
        {
            if (i + 1 < LeechNetwork.Segments)
            {
                context.DrawLine(ExcitePen, excitatory[i] + new Point(16, -4), excitatory[i + 1] + new Point(-16, -4));
                context.DrawLine(Draw.Thin, excitatory[i + 1] + new Point(-16, 4), excitatory[i] + new Point(16, 4));
                context.DrawLine(InhibitPen, inhibitory[i + 1], excitatory[i] + new Point(14, 8));
            }
            context.DrawLine(ExcitePen, excitatory[i], inhibitory[i]);
            context.DrawLine(InhibitPen, inhibitory[i] + new Point(-10, -2), excitatory[i] + new Point(4, 14));
        }

        for (int i = 0; i < LeechNetwork.Segments; i++)
        {
            bool e = last?.Excitatory[i] == true;
            bool inh = last?.Inhibitory[i] == true;
            context.DrawEllipse(e ? Draw.Excite : Draw.Silent, Draw.Outline, excitatory[i], 15, 15);
            Draw.CenteredText(context, $"E{i + 1}", excitatory[i], 11, e ? Brushes.White : Draw.TextBrush, true);
            context.DrawEllipse(inh ? Draw.Inhibit : Draw.Silent, Draw.Outline, inhibitory[i], 15, 15);
            Draw.CenteredText(context, $"I{i + 1}", inhibitory[i], 11, inh ? Brushes.White : Draw.TextBrush, true);
            double level = last == null ? 0 : Math.Min(1, last.InhibitionLevel[i] / 2.5);
            Draw.Bar(context, new Rect(inhibitory[i].X + 22, inhibitory[i].Y - 5, 46, 10), level, Draw.Inhibit);
        }

        Draw.Text(context, "красные связи — возбуждение (E→E вперёд/назад, E→I), синие — торможение (I⊣E своего и предыдущего сегмента)",
            new Point(area.X, area.Bottom - 2), 11, Draw.MutedBrush);
    }

    private void DrawRaster(DrawingContext context, Rect area)
    {
        Draw.Text(context, "Растр спайков (время →)", new Point(area.X, area.Y - 2), 12, Draw.MutedBrush);
        var plot = new Rect(area.X + 34, area.Y + 16, area.Width - 34, area.Height - 16);
        context.DrawRectangle(Brushes.White, Draw.Thin, plot);
        int rows = LeechNetwork.Segments * 2;
        double rowHeight = plot.Height / rows;
        double columnWidth = plot.Width / HistoryLength;
        for (int r = 0; r < rows; r++)
        {
            bool isExcitatory = r < LeechNetwork.Segments;
            int segment = r % LeechNetwork.Segments;
            Draw.Text(context, (isExcitatory ? "E" : "I") + (segment + 1), new Point(area.X, plot.Y + r * rowHeight + rowHeight / 2 - 8), 11);
            for (int t = 0; t < _history.Count; t++)
            {
                var step = _history[t];
                bool spike = isExcitatory ? step.Excitatory[segment] : step.Inhibitory[segment];
                if (spike)
                {
                    var cell = new Rect(plot.X + t * columnWidth, plot.Y + r * rowHeight + 1, Math.Max(1, columnWidth - 0.5), rowHeight - 2);
                    context.DrawRectangle(isExcitatory ? Draw.Excite : Draw.Inhibit, null, cell);
                }
            }
        }
        context.DrawLine(Draw.Thin, new Point(plot.X, plot.Y + plot.Height / 2), new Point(plot.Right, plot.Y + plot.Height / 2));
    }

    private void DrawActivity(DrawingContext context, Rect area)
    {
        Draw.Text(context, $"Общая активность (доля спайков E за {LeechNetwork.ActivityWindow} шагов), пунктир — порог припадка", new Point(area.X, area.Y - 18), 12, Draw.MutedBrush);
        var plot = new Rect(area.X + 34, area.Y, area.Width - 34, area.Height);
        context.DrawRectangle(Brushes.White, Draw.Thin, plot);
        double thresholdY = plot.Bottom - LeechNetwork.SeizureLevel * plot.Height;
        context.DrawLine(ThresholdPen, new Point(plot.X, thresholdY), new Point(plot.Right, thresholdY));
        Draw.Text(context, "1", new Point(area.X + 16, plot.Y - 2), 10, Draw.MutedBrush);
        Draw.Text(context, "0", new Point(area.X + 16, plot.Bottom - 12), 10, Draw.MutedBrush);

        double columnWidth = plot.Width / HistoryLength;
        for (int t = 1; t < _history.Count; t++)
        {
            var a = new Point(plot.X + (t - 1) * columnWidth, plot.Bottom - _history[t - 1].Activity * plot.Height);
            var b = new Point(plot.X + t * columnWidth, plot.Bottom - _history[t].Activity * plot.Height);
            context.DrawLine(ActivityPen, a, b);
        }
    }
}
