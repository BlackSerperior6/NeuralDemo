using Avalonia.Controls;
using NeuralDemo.Core;

namespace NeuralDemo.Desktop.Views;

public sealed class ButterflyView : UserControl
{
    private readonly ButterflyPanel _naivePanel = new() { Title = "Без защиты (1 нейрон на функцию)" };
    private readonly ButterflyPanel _protectedPanel = new() { Title = "С защитой и самокоррекцией" };
    private readonly SimulationClock _clock;
    private ButterflyNetwork _naive = null!;
    private ButterflyNetwork _protected = null!;
    private double _temperature = 20;
    private bool _sun;
    private double _errorProbability = 0.08;
    private int _replicas = 5;
    private int _seed = 1;

    public ButterflyView()
    {
        CreateNetworks();
        _clock = new SimulationClock(this, 300, Tick);

        var sidebar = new StackPanel();
        sidebar.Children.Add(Ui.Header("Среда"));
        sidebar.Children.Add(Ui.LabeledSlider("Температура, °C", -10, 50, _temperature, 0.5, "0.0", v => _temperature = v));
        sidebar.Children.Add(Ui.Check("Светит солнце", _sun, v => _sun = v));
        sidebar.Children.Add(Ui.Note("Холодно и нет солнца — крылья закрыты. Холодно и солнце — раскрыты (греется). Выше 36 °C — складываются."));

        sidebar.Children.Add(Ui.Header("Ошибки 1-го рода"));
        sidebar.Children.Add(Ui.LabeledSlider("Вероятность сбоя нейрона", 0, 0.4, _errorProbability, 0.01, "0.00", v =>
        {
            _errorProbability = v;
            _naive.ErrorProbability = v;
            _protected.ErrorProbability = v;
        }));
        sidebar.Children.Add(Ui.Note("Каждый нейрон на каждом шаге с этой вероятностью выдаёт неверный ответ. Ошибочные нейроны обведены красным."));

        sidebar.Children.Add(Ui.Header("Ошибки 2-го рода"));
        sidebar.Children.Add(Ui.LabeledSlider("Копий каждого нейрона", 1, 15, _replicas, 2, "0", v =>
        {
            _replicas = (int)v;
            CreateNetworks();
        }));
        sidebar.Children.Add(Ui.Note("Самокоррекция: каждая копия нейрона суммирует выходы всех копий предыдущего слоя (голосование большинством), " +
                                     "а мышцы-интеграторы помнят прошлое состояние. Если сбой всё же перевернул крылья, " +
                                     "на следующих шагах большинство исправных нейронов возвращает правильное поведение."));

        sidebar.Children.Add(Ui.Header("Симуляция"));
        sidebar.Children.Add(Ui.LabeledSlider("Интервал шага, мс", 30, 1000, 300, 10, "0", v => _clock.SetInterval(v)));
        sidebar.Children.Add(Ui.ButtonRow(
            Ui.MakeButton("Пауза / пуск", () => _clock.Toggle()),
            Ui.MakeButton("Шаг", Tick)));
        sidebar.Children.Add(Ui.MakeButton("Сбросить статистику", () =>
        {
            _naive.ResetStatistics();
            _protected.ResetStatistics();
            Refresh();
        }));

        var panels = new Grid();
        panels.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        panels.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Grid.SetColumn(_naivePanel, 0);
        Grid.SetColumn(_protectedPanel, 1);
        panels.Children.Add(_naivePanel);
        panels.Children.Add(_protectedPanel);

        Content = Ui.SplitLayout(sidebar, panels);
    }

    private void CreateNetworks()
    {
        _seed += 2;
        _naive = new ButterflyNetwork(1, false, _seed) { ErrorProbability = _errorProbability };
        _protected = new ButterflyNetwork(_replicas, true, _seed + 1) { ErrorProbability = _errorProbability };
        _naivePanel.Network = _naive;
        _protectedPanel.Network = _protected;
        Refresh();
    }

    private void Tick()
    {
        _naive.Step(_temperature, _sun);
        _protected.Step(_temperature, _sun);
        Refresh();
    }

    private void Refresh()
    {
        foreach (var panel in new[] { _naivePanel, _protectedPanel })
        {
            panel.Temperature = _temperature;
            panel.Sun = _sun;
            panel.InvalidateVisual();
        }
    }
}
