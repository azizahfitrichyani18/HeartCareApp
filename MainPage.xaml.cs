using HeartCareApp.Models;
using HeartCareApp.Services;

namespace HeartCareApp;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        SetupRolePicker();
    }

    private void SetupRolePicker()
    {
        var picker = this.FindByName<Picker>("RolePicker");

        if (picker == null)
            return;

        if (picker.Items.Count == 0)
        {
            picker.Items.Add("Patient");
            picker.Items.Add("Admin");
            picker.Items.Add("Health Worker");
        }

        if (picker.SelectedIndex < 0)
            picker.SelectedIndex = 0;
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        string username = GetEntryText(
            "UsernameEntry",
            "UsernameInput",
            "UserEntry",
            "EmailEntry");

        string password = GetEntryText(
            "PasswordEntry",
            "PasswordInput",
            "PassEntry");

        string role = GetPickerText(
            "RolePicker",
            "UserRolePicker",
            "RoleInput");

        if (string.IsNullOrWhiteSpace(role))
            role = "Patient";

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert(
                "Login Gagal",
                "Username dan password wajib diisi.",
                "OK");
            return;
        }

        AuthResult result = AuthService.Login(username, password, role);

        if (!result.Success || result.User == null)
        {
            await DisplayAlert(
                ":(",
                $"{result.Message}\n\nBELUM MEMILIKI AKUN? SILAKAN DAFTAR TERLEBIH DAHULU",
                "OK");
            return;
        }

        User loggedInUser = result.User;

        await OpenAfterLoginPageAsync(loggedInUser.Role);
    }

    private async Task OpenAfterLoginPageAsync(string role)
    {
        if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            if (await TryOpenPageAsync("AdminDashboardPage"))
                return;
        }

        if (role.Equals("Health Worker", StringComparison.OrdinalIgnoreCase) ||
            role.Equals("HealthWorker", StringComparison.OrdinalIgnoreCase) ||
            role.Equals("Doctor", StringComparison.OrdinalIgnoreCase) ||
            role.Equals("Tenaga Medis", StringComparison.OrdinalIgnoreCase))
        {
            if (await TryOpenPageAsync(
                    "HealthWorkerDashboardPage",
                    "DoctorDashboardPage"))
            {
                return;
            }
        }

        if (await TryOpenPageAsync("FaceVerificationPage", "FaceVerifyPage"))
            return;

        if (await TryOpenPageAsync("PatientDashboardPage"))
            return;

        await DisplayAlert(
            "Navigasi Gagal",
            "Halaman setelah login belum ditemukan.",
            "OK");
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        await OnRegisterClickedAsync();
    }

    private async void OnGoToRegisterClicked(object sender, EventArgs e)
    {
        await OnRegisterClickedAsync();
    }

    private async void OnSignUpClicked(object sender, EventArgs e)
    {
        await OnRegisterClickedAsync();
    }

    private async Task OnRegisterClickedAsync()
    {
        bool opened = await TryOpenPageAsync(
            "RegisterPage",
            "SignUpPage",
            "SignupPage");

        if (!opened)
        {
            await DisplayAlert(
                "Register",
                "Halaman register belum ditemukan. Cek nama file RegisterPage.xaml.",
                "OK");
        }
    }

    private async Task<bool> TryOpenPageAsync(params string[] possiblePageNames)
    {
        foreach (string pageName in possiblePageNames)
        {
            Type? pageType = typeof(App).Assembly
                .GetTypes()
                .FirstOrDefault(type =>
                    type.Name == pageName &&
                    typeof(Page).IsAssignableFrom(type));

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
                return true;
            }
        }

        return false;
    }

    private string GetEntryText(params string[] possibleNames)
    {
        foreach (string name in possibleNames)
        {
            var entry = this.FindByName<Entry>(name);

            if (entry != null)
                return entry.Text?.Trim() ?? string.Empty;
        }

        return string.Empty;
    }

    private string GetPickerText(params string[] possibleNames)
    {
        foreach (string name in possibleNames)
        {
            var picker = this.FindByName<Picker>(name);

            if (picker == null)
                continue;

            if (picker.SelectedItem != null)
                return picker.SelectedItem.ToString()?.Trim() ?? string.Empty;

            if (picker.SelectedIndex >= 0 && picker.SelectedIndex < picker.Items.Count)
                return picker.Items[picker.SelectedIndex]?.Trim() ?? string.Empty;
        }

        return string.Empty;
    }
}
