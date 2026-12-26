using Microsoft.Maui;
using Microsoft.Maui.Hosting;

namespace Game.Client.WinUI;

public partial class App : MauiWinUIApplication {
    public App() {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() {
        return MauiProgram.CreateMauiApp();
    }
}
