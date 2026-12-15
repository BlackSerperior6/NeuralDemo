using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using NeuralDemo.Core;

namespace NeuralDemo.Desktop.Views;

public sealed class ButterflyPanel : Control
{
    private static readonly IBrush WingBrush = new SolidColorBrush(Color.FromRgb(245, 150, 40));
    private static readonly IBrush WingInner = new SolidColorBrush(Color.FromRgb(255, 205, 110));
    private static readonly IBrush WingHot = new SolidColorBrush(Color.FromRgb(200, 120, 60));
    private static readonly IBrush BodyBrush = new SolidColorBrush(Color.FromRgb(60, 45, 35));
    private static readonly IBrush SunBrush = new SolidColorBrush(Color.FromRgb(255, 200, 40));
    private static readonly IBrush SkySun = new SolidColorBrush(Color.FromRgb(225, 240, 255));
    private static readonly IBrush SkyDark = new SolidColorBrush(Color.FromRgb(200, 205, 220));
    private static readonly IBrush SkyHot = new SolidColorBrush(Color.FromRgb(255, 225, 205));

    public string Title { get; set; } = string.Empty;

    public ButterflyNetwork? Network { get; set; }

    public double Temperature { get; set; }

    public bool Sun { get; set; }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        context.DrawRectangle(Draw.Background, null, bounds);

        double sceneHeight = Math.Max(160, bounds.Height * 0.42);
        var scene = new Rect(10, 34, bounds.Width - 20, sceneHeight - 34);
        Draw.Text(context, Title, new Point(12, 8), 16, null, true);

        var sky = Temperature > ButterflyNetwork.HotThreshold ? SkyHot : Sun ? SkySun : SkyDark;
        context.DrawRectangle(sky, Draw.Thin, scene, 8, 8);
        if (Sun)
        {
            var sunCenter = new Point(scene.Right - 36, scene.Top + 32);
            context.DrawEllipse(SunBrush, null, sunCenter, 18, 18);
            for (int i = 0; i < 8; i++)
            {
                context.DrawLine(new Pen(SunBrush, 3), Draw.OnCircle(sunCenter, 22, i * 45), Draw.OnCircle(sunCenter, 30, i * 45));
            }
        }
        Draw.Text(context, $"T = {Temperature:0.#} °C", new Point(scene.Left + 10, scene.Top + 8), 14, null, true);

        var result = Network?.LastResult;
        var state = result?.State ?? WingState.Closed;
        double scale = Math.Min(scene.Width, scene.Height) / 230.0;
        DrawButterfly(context, new Point(scene.Center.X, scene.Center.Y + 12 * scale), scale, state);

        if (result != null)
        {
            bool ok = result.State == result.Expected;
            string line = $"Крылья: {StateName(result.State)}   (нужно: {StateName(result.Expected)})";
            Draw.CenteredText(context, line, new Point(scene.Center.X, scene.Bottom - 16), 13, ok ? Draw.Good : Draw.Bad, true);
        }

        double y = scene.Bottom + 12;
        if (result == null || Network == null)
        {
            return;
        }

        Draw.Text(context, $"Слои нейронов (по {Network.Replicas} копий каждого):", new Point(12, y), 12, Draw.MutedBrush);
        y += 20;
        double labelWidth = 130;
        double available = bounds.Width - labelWidth - 24;
        double radius = Math.Clamp(available / (Network.Replicas * 2.6), 4, 10);
        double rowHeight = Math.Max(2 * radius + 6, 20);
        foreach (var layer in result.Layers)
        {
            Draw.Text(context, layer.Name, new Point(12, y + rowHeight / 2 - 8), 12);
            for (int i = 0; i < layer.Outputs.Length; i++)
            {
                var center = new Point(labelWidth + 12 + radius + i * radius * 2.6, y + rowHeight / 2);
                context.DrawEllipse(layer.Outputs[i] ? Draw.Fire : Draw.Silent, layer.Errors[i] ? Draw.ErrorPen : Draw.Thin, center, radius, radius);
            }
            y += rowHeight;
        }

        y += 8;
        Draw.Text(context, Network.SelfCorrection ? "Мышцы-интеграторы (память состояния):" : "Сигнал на мышцы:", new Point(12, y), 12, Draw.MutedBrush);
        y += 20;
        string[] names = { "закрыть", "раскрыть", "сложить" };
        double max = Network.SelfCorrection ? 1 / (1 - ButterflyNetwork.MuscleDecay) : 1;
        for (int i = 0; i < 3; i++)
        {
            Draw.Text(context, names[i], new Point(12, y), 12);
            var bar = new Rect(labelWidth + 12, y + 3, Math.Max(40, bounds.Width - labelWidth - 36), 12);
            Draw.Bar(context, bar, result.MuscleDrive[i] / max, (int)result.State == i ? Draw.Fire : Draw.MutedBrush);
            y += 20;
        }

        y += 6;
        string events = result.NeuronErrors == 0
            ? "Ошибок нейронов на этом шаге нет"
            : $"Ошибок нейронов на шаге: {result.NeuronErrors}";
        if (result.SelfCorrected)
        {
            events += "  •  САМОКОРРЕКЦИЯ";
        }
        else if (result.ErrorMasked)
        {
            events += "  •  ошибки погашены";
        }
        else if (result.State != result.Expected)
        {
            events += "  •  НЕВЕРНОЕ ПОВЕДЕНИЕ";
        }
        Draw.Text(context, events, new Point(12, y), 12, result.State == result.Expected ? Draw.TextBrush : Draw.Bad, true);
        y += 22;

        Draw.Text(context, $"Шагов: {Network.Ticks}    Точность: {Network.Accuracy:P1}", new Point(12, y), 12);
        y += 18;
        Draw.Text(context, $"Неверных шагов: {Network.WrongTicks}    Задержка реакции: {Network.ReactionDelayTicks}", new Point(12, y), 12);
        y += 18;
        Draw.Text(context, $"Ошибок нейронов всего: {Network.TotalNeuronErrors}    Погашено: {Network.MaskedNeuronErrors}", new Point(12, y), 12);
        y += 18;
        Draw.Text(context, $"Самокоррекций (возврат к норме): {Network.SelfCorrections}", new Point(12, y), 12);
    }

    private static string StateName(WingState state) => state switch
    {
        WingState.Open => "раскрыты",
        WingState.Folded => "сложены",
        _ => "закрыты"
    };

    private static void DrawButterfly(DrawingContext context, Point c, double s, WingState state)
    {
        switch (state)
        {
            case WingState.Open:
                DrawWing(context, new Point(c.X - 46 * s, c.Y - 22 * s), 44 * s, 34 * s, -15, WingBrush);
                DrawWing(context, new Point(c.X + 46 * s, c.Y - 22 * s), 44 * s, 34 * s, 15, WingBrush);
                DrawWing(context, new Point(c.X - 32 * s, c.Y + 26 * s), 28 * s, 24 * s, 20, WingBrush);
                DrawWing(context, new Point(c.X + 32 * s, c.Y + 26 * s), 28 * s, 24 * s, -20, WingBrush);
                break;
            case WingState.Closed:
                DrawWing(context, new Point(c.X - 4 * s, c.Y - 48 * s), 14 * s, 50 * s, -4, WingBrush);
                DrawWing(context, new Point(c.X + 4 * s, c.Y - 48 * s), 14 * s, 50 * s, 4, WingBrush);
                break;
            case WingState.Folded:
                DrawWing(context, new Point(c.X - 14 * s, c.Y + 22 * s), 10 * s, 38 * s, 18, WingHot);
                DrawWing(context, new Point(c.X + 14 * s, c.Y + 22 * s), 10 * s, 38 * s, -18, WingHot);
                break;
        }

        context.DrawEllipse(BodyBrush, null, new Point(c.X, c.Y + 8 * s), 6 * s, 34 * s);
        context.DrawEllipse(BodyBrush, null, new Point(c.X, c.Y - 30 * s), 7 * s, 7 * s);
        var antennaPen = new Pen(BodyBrush, Math.Max(1, 1.6 * s));
        context.DrawLine(antennaPen, new Point(c.X - 2 * s, c.Y - 35 * s), new Point(c.X - 16 * s, c.Y - 62 * s));
        context.DrawLine(antennaPen, new Point(c.X + 2 * s, c.Y - 35 * s), new Point(c.X + 16 * s, c.Y - 62 * s));
        context.DrawEllipse(BodyBrush, null, new Point(c.X - 16 * s, c.Y - 62 * s), 2.5 * s, 2.5 * s);
        context.DrawEllipse(BodyBrush, null, new Point(c.X + 16 * s, c.Y - 62 * s), 2.5 * s, 2.5 * s);
    }

    private static void DrawWing(DrawingContext context, Point center, double rx, double ry, double angle, IBrush brush)
    {
        using (Draw.Rotate(context, center, angle))
        {
            context.DrawEllipse(brush, Draw.Outline, center, rx, ry);
            context.DrawEllipse(WingInner, null, center, rx * 0.45, ry * 0.45);
        }
    }
}
