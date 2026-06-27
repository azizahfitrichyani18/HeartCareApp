namespace HeartCareApp;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        MainPage = new NavigationPage(new LandingPage())
        {
            BarBackgroundColor = Colors.White,
            BarTextColor = Color.FromArgb("#2E1065")
        };
    }
}