using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace NeuralDemo.Desktop.Views;

internal static class Draw
{
    public static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(250, 250, 252));
    public static readonly IBrush TextBrush = new SolidColorBrush(Color.FromRgb(30, 30, 40));
    public static readonly IBrush MutedBrush = new SolidColorBrush(Color.FromRgb(120, 120, 130));
    public static readonly IBrush Fire = new SolidColorBrush(Color.FromRgb(46, 160, 67));
    public static readonly IBrush Silent = new SolidColorBrush(Color.FromRgb(220, 222, 228));
    public static readonly IBrush Error = new SolidColorBrush(Color.FromRgb(220, 50, 47));
    public static readonly IBrush Excite = new SolidColorBrush(Color.FromRgb(230, 80, 60));
    public static readonly IBrush Inhibit = new SolidColorBrush(Color.FromRgb(50, 110, 220));
    public static readonly IBrush Good = new SolidColorBrush(Color.FromRgb(46, 160, 67));
    public static readonly IBrush Bad = new SolidColorBrush(Color.FromRgb(220, 50, 47));
    public static readonly IPen Outline = new Pen(new SolidColorBrush(Color.FromRgb(60, 60, 70)), 1.5);
    public static readonly IPen Thin = new Pen(new SolidColorBrush(Color.FromRgb(190, 190, 200)), 1);
    public static readonly IPen ErrorPen = new Pen(new SolidColorBrush(Color.FromRgb(220, 50, 47)), 3);

    public static FormattedText Format(string text, double size, IBrush brush, bool bold = false) =>
        new(text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, bold ? FontWeight.Bold : FontWeight.Normal),
            size,
            brush);

    public static void Text(DrawingContext context, string text, Point position, double size = 12, IBrush? brush = null, bool bold = false)
    {
        context.DrawText(Format(text, size, brush ?? TextBrush, bold), position);
    }

    public static void CenteredText(DrawingContext context, string text, Point center, double size = 12, IBrush? brush = null, bool bold = false)
    {
        var formatted = Format(text, size, brush ?? TextBrush, bold);
        context.DrawText(formatted, new Point(center.X - formatted.Width / 2, center.Y - formatted.Height / 2));
    }

    public static void Bar(DrawingContext context, Rect rect, double value, IBrush fill)
    {
        context.DrawRectangle(Silent, null, rect, 3, 3);
        double width = Math.Clamp(value, 0, 1) * rect.Width;
        if (width > 0.5)
        {
            context.DrawRectangle(fill, null, new Rect(rect.X, rect.Y, width, rect.Height), 3, 3);
        }
    }

    public static IDisposable Rotate(DrawingContext context, Point center, double degrees)
    {
        var matrix = Matrix.CreateTranslation(-center.X, -center.Y)
                     * Matrix.CreateRotation(degrees * Math.PI / 180)
                     * Matrix.CreateTranslation(center.X, center.Y);
        return context.PushTransform(matrix);
    }

    public static Point OnCircle(Point center, double radius, double degrees)
    {
        double rad = degrees * Math.PI / 180;
        return new Point(center.X + radius * Math.Sin(rad), center.Y - radius * Math.Cos(rad));
    }
}
