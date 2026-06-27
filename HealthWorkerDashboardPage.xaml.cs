using HeartCareApp.Services;

namespace HeartCareApp;

public partial class HealthWorkerDashboardPage : ContentPage
{
    public HealthWorkerDashboardPage()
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
        string username = AuthService.CurrentUser?.Username ?? "Tenaga Kesehatan";
        GreetingLabel.Text = $"Halo, {username}";

        var users = AuthService.GetUsers();

        var patients = users
            .Where(user => AuthService.NormalizeRole(user.Role) == "Patient")
            .ToList();

        TotalPatientsLabel.Text = patients.Count.ToString();

        var allHistory = MonitoringHistoryService.GetAll();

        var patientSummary = patients
            .Select(patient =>
            {
                var latest = allHistory
                    .Where(item => item.Username.Equals(patient.Username, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(item => item.RecordedAt)
                    .FirstOrDefault();

                return new
                {
                    Username = patient.Username,
                    BpmText = latest is null ? "-- BPM" : $"{latest.Bpm} BPM",
                    StatusText = latest is null ? "Belum ada data" : latest.RuleStatus,
                    DetailText = latest is null
                        ? $"Usia: {patient.Age} | Gender: {patient.Gender}"
                        : $"Kondisi: {latest.ConditionLevel} | Aktivitas: {latest.Activity}",
                    TimeText = latest is null ? "-" : latest.RecordedAt.ToString("dd/MM/yyyy HH:mm")
                };
            })
            .ToList();

        var latestHistory = allHistory
            .Take(10)
            .Select(item => new
            {
                TitleText = $"{item.Username} - {item.Bpm} BPM ({item.RuleStatus})",
                DetailText = $"Kondisi: {item.ConditionLevel} | Aktivitas: {item.Activity} | ANN: {item.AnnStatus} ({item.AnnConfidence}%) | {item.RecordedAt:dd/MM/yyyy HH:mm}"
            })
            .ToList();

        TotalPatientsLabel.Text = patients.Count.ToString();
        TotalMonitoringLabel.Text = allHistory.Count.ToString();
        AttentionCountLabel.Text = allHistory.Count(item =>
            item.ConditionLevel == "Perlu Perhatian" ||
            item.RuleStatus == "Indikasi Bradikardia" ||
            item.RuleStatus == "Indikasi Takikardia"
        ).ToString();

        PatientSummaryCollection.ItemsSource = patientSummary;
        LatestHistoryCollection.ItemsSource = latestHistory;
    }

    private void OnDashboardClicked(object sender, EventArgs e)
    {
        LoadDashboardData();
    }

    private void OnRefreshClicked(object sender, EventArgs e)
    {
        LoadDashboardData();
    }

    private async void OnHistoryClicked(object sender, EventArgs e)
    {
        var history = MonitoringHistoryService.GetAll();

        if (history.Count == 0)
        {
            await DisplayAlert("Riwayat Pasien", "Belum ada riwayat monitoring pasien.", "OK");
            return;
        }

        string message = string.Join("\n\n", history.Take(10).Select(item =>
            $"{item.RecordedAt:dd/MM/yyyy HH:mm}\n" +
            $"Pasien: {item.Username}\n" +
            $"BPM: {item.Bpm}\n" +
            $"Status: {item.RuleStatus}\n" +
            $"Kondisi: {item.ConditionLevel}"
        ));

        await DisplayAlert("Riwayat Pasien", message, "OK");
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        AuthService.Logout();
        await Navigation.PopToRootAsync();
    }
}