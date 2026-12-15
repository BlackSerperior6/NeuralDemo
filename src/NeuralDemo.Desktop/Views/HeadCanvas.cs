using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using NeuralDemo.Core;

namespace NeuralDemo.Desktop.Views;

public sealed class HeadCanvas : Control
{
    public const int HistoryLength = 240;

    private static readonly IBrush SkinBrush = new SolidColorBrush(Color.FromRgb(240, 200, 170));
    private static readonly IBrush HairBrush = new SolidColorBrush(Color.FromRgb(90, 60, 40));
    private static readonly IBrush SourceBrush = new SolidColorBrush(Color.FromRgb(120, 80, 200));
    private static readonly IBrush SqueakBrush = new SolidColorBrush(Color.FromRgb(255, 170, 0));
    private static readonly IPen RingPen = new Pen(new SolidColorBrush(Color.FromRgb(200, 200, 210)), 1, new DashStyle(new double[] { 3, 5 }, 0));
    private static readonly IPen HeadPen = new Pen(new SolidColorBrush(Color.FromRgb(46, 120, 200)), 2);
    private static readonly IPen SourcePen = new Pen(new SolidColorBrush(Color.FromRgb(120, 80, 200)), 1.5, new DashStyle(new double[] { 4, 3 }, 0));
    private static readonly IPen GazePen = new Pen(new SolidColorBrush(Color.FromArgb(120, 46, 120, 200)), 2);

    private readonly List<(double Head, double Source, bool Squeak)> _history = new();
    private Point _ringCenter;
    private double _ringRadius;

    public HeadNetwork? Network { get; set; }

    public HeadStepResult? Last { get; private set; }

    public event Action<double>? SourceAngleRequested;

    public void Add(HeadStepResult result)
    {
        Last = result;
        if (Network != null)
        {
            _history.Add((result.HeadAngle, Network.SourceAngle, result.SqueakActive));
            if (_history.Count > HistoryLength)
            {
                _history.RemoveAt(0);
            }
        }
        InvalidateVisual();
    }

    public void Clear()
    {
        _history.Clear();
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        RequestAngle(e.GetPosition(this));
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            RequestAngle(e.GetPosition(this));
        }
    }

    private void RequestAngle(Point p)
    {
        var d = p - _ringCenter;
        double distance = Math.Sqrt(d.X * d.X + d.Y * d.Y);
        if (_ringRadius <= 0 || distance > _ringRadius * 1.25 || distance < 10)
        {
            return;
        }
        double angle = Math.Atan2(d.X, -d.Y) * 180 / Math.PI;
        SourceAngleRequested?.Invoke(Math.Round(angle));
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        context.DrawRectangle(Draw.Background, null, bounds);
        if (Network == null)
        {
            return;
        }

        double sceneSize = Math.Min(bounds.Width * 0.5, bounds.Height * 0.62);
        var scene = new Rect(14, 40, sceneSize, sceneSize);
        Draw.Text(context, "Вид сверху (кликните по кругу, чтобы переставить источник звука)", new Point(14, 10), 14, null, true);
        DrawScene(context, scene);

        var panel = new Rect(scene.Right + 30, 40, Math.Max(150, bounds.Width - scene.Right - 50), sceneSize);
        DrawNeurons(context, panel);

        var plot = new Rect(48, scene.Bottom + 34, bounds.Width - 66, Math.Max(80, bounds.Height - scene.Bottom - 90));
        DrawHistory(context, plot);

        Draw.Text(context,
            $"Шагов: {Network.Ticks}    Смен направления поворота: {Network.DirectionChanges}    Реакций на писк: {Network.SqueakReactions}    Суммарный поворот: {Network.TotalRotation:0}°",
            new Point(14, plot.Bottom + 12), 12, null, true);
    }

    private void DrawScene(DrawingContext context, Rect scene)
    {
        context.DrawRectangle(Brushes.White, Draw.Thin, scene, 8, 8);
        _ringCenter = scene.Center;
        _ringRadius = scene.Width * 0.4;
        context.DrawEllipse(null, RingPen, _ringCenter, _ringRadius, _ringRadius);

        double head = Network!.HeadAngle;
        context.DrawLine(GazePen, _ringCenter, Draw.OnCircle(_ringCenter, _ringRadius, head));
        context.DrawLine(SourcePen, _ringCenter, Draw.OnCircle(_ringCenter, _ringRadius, Network.SourceAngle));

        var source = Draw.OnCircle(_ringCenter, _ringRadius, Network.SourceAngle);
        double loud = 6 + 14 * Math.Clamp(Network.Volume, 0, 1);
        context.DrawEllipse(SourceBrush, null, source, loud, loud);
        for (int i = 1; i <= 2; i++)
        {
            context.DrawEllipse(null, new Pen(SourceBrush, 1), source, loud + i * 7, loud + i * 7);
        }
        Draw.CenteredText(context, "♪", source, 14, Brushes.White, true);

        if (Network.SqueakActive)
        {
            var squeak = Draw.OnCircle(_ringCenter, _ringRadius * 0.85, Network.SqueakAngle);
            context.DrawEllipse(SqueakBrush, Draw.Outline, squeak, 14, 14);
            Draw.CenteredText(context, "!", squeak, 16, Draw.TextBrush, true);
            Draw.CenteredText(context, "писк", squeak + new Point(0, 24), 12, Draw.TextBrush, true);
        }

        double r = scene.Width * 0.12;
        using (Draw.Rotate(context, _ringCenter, head))
        {
            var c = _ringCenter;
            var leftEar = new Point(c.X - r, c.Y);
            var rightEar = new Point(c.X + r, c.Y);
            double left = Last?.LeftEar ?? 0;
            double right = Last?.RightEar ?? 0;
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(60 + 180 * Math.Clamp(left, 0, 1)), 46, 160, 67)), null, leftEar, r * 0.45, r * 0.45);
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb((byte)(60 + 180 * Math.Clamp(right, 0, 1)), 46, 160, 67)), null, rightEar, r * 0.45, r * 0.45);
            context.DrawEllipse(SkinBrush, Draw.Outline, leftEar, r * 0.22, r * 0.32);
            context.DrawEllipse(SkinBrush, Draw.Outline, rightEar, r * 0.22, r * 0.32);
            context.DrawEllipse(SkinBrush, Draw.Outline, c, r, r * 1.1);
            context.DrawEllipse(HairBrush, null, new Point(c.X, c.Y + r * 0.25), r * 0.85, r * 0.8);

            var nose = new StreamGeometry();
            using (var g = nose.Open())
            {
                g.BeginFigure(new Point(c.X - r * 0.18, c.Y - r * 1.02), true);
                g.LineTo(new Point(c.X, c.Y - r * 1.35));
                g.LineTo(new Point(c.X + r * 0.18, c.Y - r * 1.02));
                g.EndFigure(true);
            }
            context.DrawGeometry(SkinBrush, Draw.Outline, nose);
            Draw.CenteredText(context, "Л", new Point(c.X - r * 1.75, c.Y), 12, Draw.TextBrush, true);
            Draw.CenteredText(context, "П", new Point(c.X + r * 1.75, c.Y), 12, Draw.TextBrush, true);
        }

        string turn = Last?.Turn switch
        {
            TurnDirection.Left => "← поворот влево",
            TurnDirection.Right => "поворот вправо →",
            _ => "голова неподвижна"
        };
        Draw.CenteredText(context, turn, new Point(scene.Center.X, scene.Bottom - 16), 13, Draw.TextBrush, true);
        double error = HeadNetwork.Normalize(Network.SourceAngle - head);
        Draw.Text(context, $"Отклонение от источника: {error:0}°", new Point(scene.X + 10, scene.Y + 8), 12, Draw.MutedBrush);
    }

    private void DrawNeurons(DrawingContext context, Rect panel)
    {
        var last = Last;
        double y = panel.Y;
        Draw.Text(context, "Нейроны", new Point(panel.X, y), 14, null, true);
        y += 26;

        double barWidth = panel.Width - 150;
        void Row(string name, double value, double max, IBrush brush)
        {
            Draw.Text(context, name, new Point(panel.X, y), 12);
            Draw.Bar(context, new Rect(panel.X + 150, y + 3, barWidth, 12), max <= 0 ? 0 : value / max, brush);
            y += 24;
        }

        Row("Левое ухо", last?.LeftEar ?? 0, 1.5, Draw.Fire);
        Row("Правое ухо", last?.RightEar ?? 0, 1.5, Draw.Fire);
        y += 6;
        Row("Разность Л−П", last?.LeftDifference ?? 0, 1, Draw.Excite);
        Row("Разность П−Л", last?.RightDifference ?? 0, 1, Draw.Excite);
        y += 6;
        bool filter = Network!.AntiJitter;
        double motorMax = filter ? 0.6 : 1;
        Row("Мотор «влево»", last?.LeftMotor ?? 0, motorMax, Last?.Turn == TurnDirection.Left ? Draw.Fire : Draw.MutedBrush);
        Row("Мотор «вправо»", last?.RightMotor ?? 0, motorMax, Last?.Turn == TurnDirection.Right ? Draw.Fire : Draw.MutedBrush);
        Row("Подавление писка", last?.Suppression ?? 0, 1, Draw.Inhibit);

        if (filter)
        {
            double markStart = panel.X + 150 + barWidth * HeadNetwork.StartThreshold / motorMax;
            double markStop = panel.X + 150 + barWidth * HeadNetwork.StopThreshold / motorMax;
            double top = y - 24 * 3 - 4;
            context.DrawLine(Draw.ErrorPen, new Point(markStart, top), new Point(markStart, top + 44));
            context.DrawLine(new Pen(Draw.MutedBrush, 2), new Point(markStop, top), new Point(markStop, top + 44));
            y += 4;
            Draw.Text(context, "красная метка — порог старта поворота, серая — порог остановки (гистерезис)", new Point(panel.X, y), 11, Draw.MutedBrush);
            y += 18;
        }

        y += 8;
        string[] lines = filter
            ? new[]
            {
                "Защита от дёрганья включена:",
                "• мёртвая зона: маленькая разность громкости игнорируется;",
                "• моторные нейроны — интеграторы: нужен устойчивый сигнал",
                "  несколько шагов подряд, короткий писк не успевает их зарядить;",
                "• гистерезис: старт при высоком пороге, стоп при низком;",
                "• взаимное торможение моторов «влево» и «вправо»;",
                "• нейрон новизны тормозит моторы при резком всплеске звука."
            }
            : new[]
            {
                "Защита выключена: голова поворачивается на каждом шаге",
                "пропорционально разности громкости ушей — шум и писки",
                "заставляют её дёргаться туда-сюда."
            };
        foreach (string line in lines)
        {
            Draw.Text(context, line, new Point(panel.X, y), 12, Draw.MutedBrush);
            y += 17;
        }
    }

    private void DrawHistory(DrawingContext context, Rect plot)
    {
        Draw.Text(context, "Угол головы (синий) и направление на источник (фиолетовый пунктир), оранжевым — моменты писка", new Point(plot.X - 34, plot.Y - 22), 12, Draw.MutedBrush);
        context.DrawRectangle(Brushes.White, Draw.Thin, plot);
        foreach (double mark in new[] { -180.0, -90, 0, 90, 180 })
        {
            double y = plot.Center.Y - mark / 360 * plot.Height;
            context.DrawLine(Draw.Thin, new Point(plot.X, y), new Point(plot.Right, y));
            Draw.Text(context, $"{mark:0}°", new Point(plot.X - 40, y - 8), 10, Draw.MutedBrush);
        }

        double step = plot.Width / HistoryLength;
        for (int i = 0; i < _history.Count; i++)
        {
            if (_history[i].Squeak)
            {
                context.DrawRectangle(new SolidColorBrush(Color.FromArgb(90, 255, 170, 0)), null, new Rect(plot.X + i * step, plot.Y, Math.Max(1, step), plot.Height));
            }
        }
        for (int i = 1; i < _history.Count; i++)
        {
            DrawSegment(context, plot, step, i, _history[i - 1].Source, _history[i].Source, SourcePen);
            DrawSegment(context, plot, step, i, _history[i - 1].Head, _history[i].Head, HeadPen);
        }
    }

    private static void DrawSegment(DrawingContext context, Rect plot, double step, int i, double a, double b, IPen pen)
    {
        if (Math.Abs(a - b) > 180)
        {
            return;
        }
        var p1 = new Point(plot.X + (i - 1) * step, plot.Center.Y - a / 360 * plot.Height);
        var p2 = new Point(plot.X + i * step, plot.Center.Y - b / 360 * plot.Height);
        context.DrawLine(pen, p1, p2);
    }
}
