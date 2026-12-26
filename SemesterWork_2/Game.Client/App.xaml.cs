namespace Game.Client;

public partial class App : Application {
    public App() {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
    }

    protected override Window CreateWindow(IActivationState? activationState) {
        var page = new MainPage();
        var window = new Window(page) {
            Title = "Цербер",
            Width = 1050, Height = 660,
            MinimumWidth = 730, MinimumHeight = 520
        };
        window.Destroying += page.OnWindowDestroying;
        return window;
    }
}
