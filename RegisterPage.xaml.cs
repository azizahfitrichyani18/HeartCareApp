using HeartCareApp.Models;
using HeartCareApp.Services;

namespace HeartCareApp;

public partial class RegisterPage : ContentPage
{
    public RegisterPage()
    {
        InitializeComponent();
        SetupPickers();
    }

    private void SetupPickers()
    {
        var rolePicker = this.FindByName<Picker>("RolePicker");

        if (rolePicker != null)
        {
            if (rolePicker.Items.Count == 0)
            {
                rolePicker.Items.Add("Patient");
                rolePicker.Items.Add("Admin");
                rolePicker.Items.Add("Health Worker");
            }

            if (rolePicker.SelectedIndex < 0)
                rolePicker.SelectedIndex = 0;
        }

        var genderPicker = this.FindByName<Picker>("GenderPicker");

        if (genderPicker != null)
        {
            if (genderPicker.Items.Count == 0)
            {
                genderPicker.Items.Add("Laki-laki");
                genderPicker.Items.Add("Perempuan");
            }

            if (genderPicker.SelectedIndex < 0)
                genderPicker.SelectedIndex = 0;
        }
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        await RegisterAsync();
    }

    private async void OnFaceRegisterClicked(object sender, EventArgs e)
    {
        await RegisterAsync();
    }

    private async Task RegisterAsync()
    {
        string username = GetEntryText("UsernameEntry", "UsernameInput", "UserEntry");
        string password = GetEntryText("PasswordEntry", "PasswordInput", "PassEntry");
        string ageText = GetEntryText("AgeEntry", "AgeInput");
        string gender = GetPickerText("GenderPicker", "GenderInput");
        string role = GetPickerText("RolePicker", "UserRolePicker", "RoleInput");

        if (string.IsNullOrWhiteSpace(role))
            role = "Patient";

        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(ageText) ||
            string.IsNullOrWhiteSpace(gender))
        {
            await DisplayAlert(
                "Data Belum Lengkap",
                "Mohon isi username, password, usia, gender, dan role terlebih dahulu.",
                "OK");
            return;
        }

        if (!int.TryParse(ageText, out int age) || age <= 0)
        {
            await DisplayAlert(
                "Usia Tidak Valid",
                "Usia harus berupa angka yang valid.",
                "OK");
            return;
        }

        User? existingUser = AuthService.GetUserByUsername(username);

        if (existingUser != null)
        {
            await DisplayAlert(
                "Username Sudah Dipakai",
                "Gunakan username lain karena username tersebut sudah terdaftar.",
                "OK");
            return;
        }

        // Registrasi tidak boleh memakai sesi akun sebelumnya.
        AuthService.Logout();

        var user = new User
        {
            Username = username.Trim(),
            Password = password,
            Age = age,
            Gender = gender,
            Role = AuthService.NormalizeRole(role),
            IsFaceRegistered = false,
            Status = "Aktif",
            CreatedAt = DateTime.Now
        };

        AuthService.PendingRegistration = user;

        Preferences.Set("pending_username", user.Username);
        Preferences.Set("pending_role", user.Role);

        await Navigation.PushAsync(new FaceRegisterPage());
    }

    private async void OnBackToLoginClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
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
