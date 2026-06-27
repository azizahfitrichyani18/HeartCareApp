using Microsoft.Extensions.DependencyInjection;

namespace HeartCareApp;

public partial class LandingPage : ContentPage
{
    public LandingPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        await OpenPageAsync(
            "LoginPage",
            "MainPage",
            "AuthPage");
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        await OpenPageAsync(
            "RegisterPage",
            "SignUpPage",
            "SignupPage",
            "MainPage",
            "LoginPage");
    }

    private async Task OpenPageAsync(params string[] possiblePageNames)
    {
        foreach (string pageName in possiblePageNames)
        {
            Type? pageType = typeof(App).Assembly
                .GetTypes()
                .FirstOrDefault(t =>
                    t.Name == pageName &&
                    typeof(Page).IsAssignableFrom(t));

            if (pageType == null)
                continue;

            object? pageObject = null;

            try
            {
                pageObject = Handler?.MauiContext?.Services.GetService(pageType);
            }
            catch
            {
                pageObject = null;
            }

            if (pageObject == null)
            {
                try
                {
                    pageObject = Activator.CreateInstance(pageType);
                }
                catch
                {
                    pageObject = null;
                }
            }

            if (pageObject is Page page)
            {
                await Navigation.PushAsync(page);
                return;
            }
        }

        await DisplayAlert(
            "Halaman Tidak Ditemukan",
            "Page login/register belum ditemukan. Cek nama file login kamu, misalnya LoginPage.xaml atau MainPage.xaml.",
            "OK");
    }
}