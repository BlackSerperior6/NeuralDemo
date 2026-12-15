using Avalonia.Controls;
using NeuralDemo.Core;

namespace NeuralDemo.Desktop.Views;

public sealed class LeechView : UserControl
{
    private readonly LeechNetwork _network = new(11);
    private readonly LeechCanvas _canvas = new();
    private readonly SimulationClock _clock;

    public LeechView()
    {
        _canvas.Network = _network;
        _clock = new SimulationClock(this, 120, Tick);

        var sidebar = new StackPanel();
        sidebar.Children.Add(Ui.Header("Тормозные нейроны"));
        sidebar.Children.Add(Ui.Check("Торможение включено", _network.InhibitionEnabled, v => _network.InhibitionEnabled = v));
        sidebar.Children.Add(Ui.LabeledSlider("Сила торможения", 0, 2, _network.InhibitionStrength, 0.05, "0.00", v => _network.InhibitionStrength = v));
        sidebar.Children.Add(Ui.Note("Каждый спазм (спайк E) возбуждает соседние сегменты и сам себя. Без торможения возбуждение " +
                                     "циркулирует по цепочке и все сегменты бьются непрерывно — припадок. Тормозной нейрон I сразу " +
                                     "после спайка гасит свой сегмент и предыдущий, поэтому спазм проходит одной волной от головы к хвосту и затухает."));

        sidebar.Children.Add(Ui.Header("Возбуждение"));
        sidebar.Children.Add(Ui.LabeledSlider("Шум на входе нейронов", 0, 0.6, _network.Noise, 0.01, "0.00", v => _network.Noise = v));
        sidebar.Children.Add(Ui.LabeledSlider("Вероятность спонтанного спазма", 0, 0.2, _network.SpontaneousProbability, 0.005, "0.000", v => _network.SpontaneousProbability = v));
        sidebar.Children.Add(Ui.Note("Ручной спазм сегмента:"));
        sidebar.Children.Add(Ui.ButtonRow(
            Ui.MakeButton("1", () => _network.Stimulate(0)),
            Ui.MakeButton("2", () => _network.Stimulate(1)),
            Ui.MakeButton("3", () => _network.Stimulate(2)),
            Ui.MakeButton("4", () => _network.Stimulate(3))));
        sidebar.Children.Add(Ui.MakeButton("Спазм всех сегментов сразу", _network.StimulateAll));

        sidebar.Children.Add(Ui.Header("Симуляция"));
        sidebar.Children.Add(Ui.LabeledSlider("Интервал шага, мс", 20, 600, 120, 10, "0", v => _clock.SetInterval(v)));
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

    private void Tick()
    {
        _canvas.Add(_network.Step());
    }
}
