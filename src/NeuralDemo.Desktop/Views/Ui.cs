using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace NeuralDemo.Desktop.Views;

internal static class Ui
{
    public static TextBlock Header(string text) => new()
    {
        Text = text,
        FontSize = 16,
        FontWeight = FontWeight.Bold,
        Margin = new Thickness(0, 12, 0, 4)
    };

    public static TextBlock Note(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = new SolidColorBrush(Color.FromRgb(90, 90, 90)),
        FontSize = 12,
        Margin = new Thickness(0, 4, 0, 4)
    };

    public static Control LabeledSlider(string title, double min, double max, double value, double step, string format, Action<double> changed)
    {
        var label = new TextBlock
        {
            Text = $"{title}: {value.ToString(format, CultureInfo.CurrentCulture)}",
            Margin = new Thickness(0, 6, 0, 0)
        };
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            SmallChange = step,
            LargeChange = step * 5,
            TickFrequency = step,
            IsSnapToTickEnabled = true
        };
        slider.PropertyChanged += (_, e) =>
        {
            if (e.Property == RangeBase.ValueProperty)
            {
                label.Text = $"{title}: {slider.Value.ToString(format, CultureInfo.CurrentCulture)}";
                changed(slider.Value);
            }
        };
        var panel = new StackPanel();
        panel.Children.Add(label);
        panel.Children.Add(slider);
        return panel;
    }

    public static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var box = new CheckBox
        {
            Content = text,
            IsChecked = value,
            Margin = new Thickness(0, 6, 0, 0)
        };
        box.Click += (_, _) => changed(box.IsChecked == true);
        return box;
    }

    public static Button MakeButton(string text, Action click)
    {
        var button = new Button
        {
            Content = text,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 0)
        };
        button.Click += (_, _) => click();
        return button;
    }

    public static Grid ButtonRow(params Button[] buttons)
    {
        var grid = new Grid();
        for (int i = 0; i < buttons.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            buttons[i].Margin = new Thickness(i == 0 ? 0 : 2, 4, i == buttons.Length - 1 ? 0 : 2, 0);
            Grid.SetColumn(buttons[i], i);
            grid.Children.Add(buttons[i]);
        }
        return grid;
    }

    public static Grid SplitLayout(Control sidebar, Control content)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(320)));
        grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        var scroll = new ScrollViewer
        {
            Content = sidebar,
            Padding = new Thickness(8, 0, 16, 8)
        };
        Grid.SetColumn(scroll, 0);
        grid.Children.Add(scroll);

        var border = new Border
        {
            Child = content,
            BorderBrush = new SolidColorBrush(Color.FromRgb(210, 210, 210)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Margin = new Thickness(4)
        };
        Grid.SetColumn(border, 1);
        grid.Children.Add(border);
        return grid;
    }
}

internal sealed class SimulationClock
{
    private readonly DispatcherTimer _timer;
    private bool _attached;

    public SimulationClock(Control owner, double intervalMs, Action tick)
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(intervalMs) };
        _timer.Tick += (_, _) => tick();
        owner.AttachedToVisualTree += (_, _) =>
        {
            _attached = true;
            Update();
        };
        owner.DetachedFromVisualTree += (_, _) =>
        {
            _attached = false;
            Update();
        };
    }

    public bool Running { get; private set; } = true;

    public void SetInterval(double intervalMs)
    {
        _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(10, intervalMs));
    }

    public void Toggle()
    {
        Running = !Running;
        Update();
    }

    private void Update()
    {
        if (_attached && Running)
        {
            _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
    }
}
