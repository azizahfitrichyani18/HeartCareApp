using Microsoft.UI.Xaml;

namespace HeartCareApp.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() => HeartCareApp.MauiProgram.CreateMauiApp();
}
