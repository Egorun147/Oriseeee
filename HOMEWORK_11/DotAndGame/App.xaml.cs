using Microsoft.Maui.Controls;

namespace DotAndGame;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var page = new MainPage();
        var window = new Window(page) { Title = "DotAndGame" };
        window.Destroying += page.OnWindowDestroying;
        return window;
    }
}
