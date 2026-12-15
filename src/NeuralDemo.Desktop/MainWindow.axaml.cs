using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace NeuralDemo.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
