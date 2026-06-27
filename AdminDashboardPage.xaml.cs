using HeartCareApp.Services;

namespace HeartCareApp;

public partial class AdminDashboardPage : ContentPage
{
    public AdminDashboardPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadDashboardData();
    }

    private void LoadDashboardData()
    {
        string username = AuthService.CurrentUser?.Username ?? "Admin";
        GreetingLabel.Text = $"Halo, {username}";

        var users = AuthService.GetUsers().ToList();
        var history = MonitoringHistoryService.GetAll();

        int totalPatients = users.Count(user =>
            AuthService.NormalizeRole(user.Role) == "Patient");

        int totalHealthWorkers = users.Count(user =>
            AuthService.NormalizeRole(user.Role) == "Health Worker");

        TotalUsersLabel.Text = users.Count.ToString();
        TotalPatientsLabel.Text = totalPatients.ToString();
        TotalHealthWorkersLabel.Text = totalHealthWorkers.ToString();
        TotalMonitoringLabel.Text = history.Count.ToString();

        var userItems = users
            .OrderBy(user => AuthService.NormalizeRole(user.Role))
            .ThenBy(user => user.Username)
            .Select(user => new
            {
                user.Username,
                Role = AuthService.NormalizeRole(user.Role),
                AgeText = $"{user.Age} tahun",
                DetailText = $"Gender: {user.Gender} | Wajah: {(user.IsFaceRegistered ? "Terdaftar" : "Belum")}",
                StatusText = user.Status
            })
            .ToList();

        UsersCollection.ItemsSource = userItems;

        SystemStatusLabel.Text =
            $"Sistem aktif | Total akun: {users.Count} | Pasien: {totalPatients} | Tenaga Kesehatan: {totalHealthWorkers} | Total data monitoring: {history.Count}";
    }

    private void OnDashboardClicked(object sender, EventArgs e)
    {
        LoadDashboardData();
    }

    private void OnRefreshClicked(object sender, EventArgs e)
    {
        LoadDashboardData();
    }

    private async void OnUsersClicked(object sender, EventArgs e)
    {
        var users = AuthService.GetUsers().ToList();

        if (users.Count == 0)
        {
            await DisplayAlert("Data Pengguna", "Belum ada data pengguna.", "OK");
            return;
        }

        string message = string.Join("\n\n", users.Select(user =>
            $"Username: {user.Username}\n" +
            $"Role: {AuthService.NormalizeRole(user.Role)}\n" +
            $"Umur: {user.Age}\n" +
            $"Gender: {user.Gender}\n" +
            $"Status wajah: {(user.IsFaceRegistered ? "Terdaftar" : "Belum terdaftar")}\n" +
            $"Status akun: {user.Status}"
        ));

        await DisplayAlert("Data Pengguna", message, "OK");
    }

    private async void OnClearDemoDataClicked(object sender, EventArgs e)
    {
        await DisplayAlert(
            "Informasi",
            "Fitur hapus data demo belum diaktifkan agar data pengujian tidak terhapus secara tidak sengaja.",
            "OK"
        );
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        AuthService.Logout();
        await Navigation.PopToRootAsync();
    }
}