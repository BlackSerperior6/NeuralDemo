using Avalonia.Controls;
using NeuralDemo.Core;

namespace NeuralDemo.Desktop.Views;

public sealed class HeadView : UserControl
{
    private readonly HeadNetwork _network = new(21);
    private readonly HeadCanvas _canvas = new();
    private readonly SimulationClock _clock;
    private readonly Random _random = new(5);
    private double _squeakVolume = 1.0;
    private int _squeakDuration = 4;
    private bool _moving;
    private bool _randomSqueaks;
    private double _movingSpeed = 1.0;
    private Slider? _sourceSlider;

    public HeadView()
    {
        _canvas.Network = _network;
        _clock = new SimulationClock(this, 50, Tick);
        _canvas.SourceAngleRequested += angle =>
        {
            _network.SourceAngle = angle;
            SyncSourceSlider();
        };

        var sidebar = new StackPanel();
        sidebar.Children.Add(Ui.Header("Источник звука"));
        var sourceControl = Ui.LabeledSlider("Направление, °", -180, 180, _network.SourceAngle, 1, "0", v => _network.SourceAngle = v);
        _sourceSlider = FindSlider(sourceControl);
        sidebar.Children.Add(sourceControl);
        sidebar.Children.Add(Ui.LabeledSlider("Громкость", 0.05, 1, _network.Volume, 0.05, "0.00", v => _network.Volume = v));
        sidebar.Children.Add(Ui.Check("Источник медленно движется", _moving, v => _moving = v));
        sidebar.Children.Add(Ui.LabeledSlider("Скорость движения, °/шаг", 0.2, 5, _movingSpeed, 0.1, "0.0", v => _movingSpeed = v));
        sidebar.Children.Add(Ui.LabeledSlider("Шум в ушах", 0, 0.3, _network.Noise, 0.01, "0.00", v => _network.Noise = v));

        sidebar.Children.Add(Ui.Header("Писк"));
        sidebar.Children.Add(Ui.LabeledSlider("Громкость писка", 0.2, 2, _squeakVolume, 0.1, "0.0", v => _squeakVolume = v));
        sidebar.Children.Add(Ui.LabeledSlider("Длительность писка, шагов", 1, 10, _squeakDuration, 1, "0", v => _squeakDuration = (int)v));
        sidebar.Children.Add(Ui.ButtonRow(
            Ui.MakeButton("Слева", () => Squeak(-90)),
            Ui.MakeButton("Справа", () => Squeak(90))));
        sidebar.Children.Add(Ui.MakeButton("В случайном месте", () => Squeak(_random.Next(-180, 180))));
        sidebar.Children.Add(Ui.Check("Случайные писки (часто)", false, v => _randomSqueaks = v));

        sidebar.Children.Add(Ui.Header("Защита от дёрганья"));
        sidebar.Children.Add(Ui.Check("Включена", _network.AntiJitter, v =>
        {
            _network.AntiJitter = v;
            _network.ResetStatistics();
            _canvas.Clear();
        }));
        sidebar.Children.Add(Ui.LabeledSlider("Мёртвая зона", 0, 0.2, _network.DeadZone, 0.01, "0.00", v => _network.DeadZone = v));
        sidebar.Children.Add(Ui.Note("Если громче в правом ухе — поворот вправо, если в левом — влево. Когда звук прямо впереди, громкости равны и голова останавливается."));

        sidebar.Children.Add(Ui.Header("Симуляция"));
        sidebar.Children.Add(Ui.LabeledSlider("Интервал шага, мс", 20, 400, 50, 10, "0", v => _clock.SetInterval(v)));
        sidebar.Children.Add(Ui.ButtonRow(
            Ui.MakeButton("Пауза / пуск", () => _clock.Toggle()),
            Ui.MakeButton("Шаг", Tick)));
        sidebar.Children.Add(Ui.MakeButton("Сбросить статистику", () =>
        {
            _network.ResetStatistics();
            _canvas.Clear();
        }));

        Content = Ui.SplitLayout(sidebar, _canvas);
    }


    private void Squeak(double relativeAngle)
    {
        _network.Squeak(_network.HeadAngle + relativeAngle, _squeakVolume, _squeakDuration);
    }

    private void Tick()
    {
        if (_moving)
        {
            _network.SourceAngle = HeadNetwork.Normalize(_network.SourceAngle + _movingSpeed);
            SyncSourceSlider();
        }
        if (_randomSqueaks && !_network.SqueakActive && _random.NextDouble() < 0.04)
        {
            Squeak(_random.Next(-180, 180));
        }
        _canvas.Add(_network.Step());
    }

    private void SyncSourceSlider()
    {
        if (_sourceSlider != null && Math.Abs(_sourceSlider.Value - _network.SourceAngle) > 0.5)
        {
            _sourceSlider.Value = Math.Round(_network.SourceAngle);
        }
    }

    private static Slider? FindSlider(Control control)
    {
        if (control is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                if (child is Slider slider)
                {
                    return slider;
                }
            }
        }
        return null;
    }
}
