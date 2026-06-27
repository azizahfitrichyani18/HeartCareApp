using HeartCareApp.Models;
using HeartCareApp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;

namespace HeartCareApp;

public partial class PatientDashboardPage : ContentPage
{
    private readonly MonitoringHistoryService _historyService = new MonitoringHistoryService();

    public PatientDashboardPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadDashboardDataAsync();
    }

    private async Task LoadDashboardDataAsync()
    {
        string username = GetCurrentUsername();

        GreetingLabel.Text = string.IsNullOrWhiteSpace(username)
            ? "Halo, Pengguna"
            : $"Halo, {username}";

        List<MonitoringHistoryItem> history =
            await _historyService.GetByUsernameAsync(username);

        if (history.Count == 0)
        {
            ClearLatestMonitoringPreferences();
            UpdateDashboardLabels(
                "--",
                "Belum ada data",
                "Belum ada data",
                "Belum ada data",
                "-");
            ShowEmptyHistory();
            return;
        }

        MonitoringHistoryItem latest = history
            .OrderByDescending(x => x.RecordedAt)
            .First();

        string bpm = latest.Bpm.ToString();
        string ruleBased = latest.RuleStatus;
        string fuzzy = latest.ConditionLevel;
        string ann = latest.AnnStatus;
        string time = latest.RecordedAt.ToString("dd MMM yyyy, HH:mm");

        Preferences.Set("latest_bpm", bpm);
        Preferences.Set("latest_rule_based", ruleBased);
        Preferences.Set("latest_fuzzy", fuzzy);
        Preferences.Set("latest_ann", ann);
        Preferences.Set("latest_monitoring_time", time);

        Preferences.Set($"latest_bpm_{username}", bpm);
        Preferences.Set($"latest_rule_based_{username}", ruleBased);
        Preferences.Set($"latest_fuzzy_{username}", fuzzy);
        Preferences.Set($"latest_ann_{username}", ann);
        Preferences.Set($"latest_monitoring_time_{username}", time);

        UpdateDashboardLabels(bpm, ruleBased, fuzzy, ann, time);
        ShowHistoryInDashboard(history);
    }

    private async void OnDashboardClicked(object sender, EventArgs e)
    {
        await LoadDashboardDataAsync();
    }

    private async void OnMonitoringClicked(object sender, EventArgs e)
    {
        await OpenMonitoringPageAsync();
    }

    private async void OnHistoryClicked(object sender, EventArgs e)
    {
        string username = GetCurrentUsername();
        List<MonitoringHistoryItem> history =
            await _historyService.GetByUsernameAsync(username);

        if (history.Count == 0)
        {
            await DisplayAlert(
                "Riwayat Monitoring",
                "Belum ada riwayat monitoring untuk akun ini.",
                "OK");
            return;
        }

        string message = string.Join("\n\n", history
            .OrderByDescending(x => x.RecordedAt)
            .Take(10)
            .Select((item, index) =>
$"""
Riwayat {index + 1}
Waktu: {item.RecordedAt:dd MMM yyyy, HH:mm}
BPM: {item.Bpm}
Rule-Based: {item.RuleStatus}
Fuzzy: {item.ConditionLevel}
ANN: {item.AnnStatus}
Aktivitas: {item.Activity}
"""));

        await DisplayAlert("Riwayat Monitoring", message, "OK");
    }

    private async void OnSettingsClicked(object sender, EventArgs e)
    {
        await DisplayAlert(
            "Pengaturan",
            "Halaman pengaturan belum diimplementasikan pada prototype ini.",
            "OK");
    }

    private async void OnChatAiClicked(object sender, EventArgs e)
    {
        var chatService = Handler?.MauiContext?.Services.GetService<AiChatService>();

        if (chatService == null)
        {
            await DisplayAlert(
                "Error",
                "Service AI belum terbaca. Cek MauiProgram.cs.",
                "OK");
            return;
        }

        await Navigation.PushAsync(new AiChatPage(chatService));
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        AuthService.Logout();
        await Navigation.PopToRootAsync();
    }

    private async Task OpenMonitoringPageAsync()
    {
        string[] possiblePageNames =
        {
            "MonitoringBpmPage",
            "MonitoringPage",
            "BpmMonitoringPage",
            "MonitoringBpmPage",
            "PatientMonitoringPage",
            "BPMMonitoringPage"
        };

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
            "Monitoring",
            "Page monitoring BPM belum ditemukan. Cek nama file page monitoring kamu.",
            "OK");
    }

    private string GetCurrentUsername()
    {
        string username = Preferences.Get("current_username", string.Empty);

        if (string.IsNullOrWhiteSpace(username))
            username = Preferences.Get("logged_in_username", string.Empty);

        if (string.IsNullOrWhiteSpace(username))
            username = Preferences.Get("username", string.Empty);

        return username.Trim();
    }

    private void ClearLatestMonitoringPreferences()
    {
        Preferences.Set("latest_bpm", "-");
        Preferences.Set("latest_rule_based", "Belum ada data");
        Preferences.Set("latest_fuzzy", "Belum ada data");
        Preferences.Set("latest_ann", "Belum ada data");
        Preferences.Set("latest_monitoring_time", "-");
    }

    private void UpdateDashboardLabels(
        string bpm,
        string ruleBased,
        string fuzzy,
        string ann,
        string time)
    {
        bool hasData = bpm != "--" && bpm != "-" && !string.IsNullOrWhiteSpace(bpm);

        UpdateOptionalLabel("BpmValueLabel", hasData ? $"{bpm} BPM" : "-- BPM");
        UpdateOptionalLabel("LatestBpmLabel", hasData ? $"{bpm} BPM" : "-- BPM");
        UpdateOptionalLabel("BpmLabel", bpm);

        UpdateOptionalLabel("RuleBasedValueLabel", ruleBased);
        UpdateOptionalLabel("RuleBasedLabel", ruleBased);

        UpdateOptionalLabel("FuzzyValueLabel", fuzzy);
        UpdateOptionalLabel("FuzzyLabel", fuzzy);

        UpdateOptionalLabel("AnnValueLabel", ann);
        UpdateOptionalLabel("AnnLabel", ann);

        UpdateOptionalLabel("SensorStatusLabel", hasData ? "Connected" : "Not Connected");
        UpdateOptionalLabel("RiskStatusLabel", fuzzy);
        UpdateOptionalLabel("StatusValueLabel", fuzzy);

        UpdateOptionalLabel("HistoryTitleLabel", "Riwayat Monitoring Terakhir");
        UpdateOptionalLabel("HistoryBpmLabel", hasData ? $"BPM: {bpm}" : "");
        UpdateOptionalLabel("HistoryRuleBasedLabel", hasData ? $"Rule-Based: {ruleBased}" : "");
        UpdateOptionalLabel("HistoryFuzzyLabel", hasData ? $"Fuzzy: {fuzzy}" : "");
        UpdateOptionalLabel("HistoryAnnLabel", hasData ? $"ANN: {ann}" : "");
        UpdateOptionalLabel("HistoryTimeLabel", hasData ? $"Waktu: {time}" : "");
    }

    private void ShowEmptyHistory()
    {
        SetOptionalLabelVisible("EmptyHistoryLabel", true);
        SetOptionalLabelVisible("HistorySummaryLabel", true);

        UpdateOptionalLabel("EmptyHistoryLabel", "Belum ada riwayat monitoring");
        UpdateOptionalLabel("HistorySummaryLabel", "Ambil data BPM terlebih dahulu untuk menampilkan riwayat.");

        var historyLayout = this.FindByName<VerticalStackLayout>("HistoryListLayout");

        if (historyLayout != null)
            historyLayout.Children.Clear();
    }

    private void ShowHistoryInDashboard(List<MonitoringHistoryItem> history)
    {
        var orderedHistory = history
            .OrderByDescending(x => x.RecordedAt)
            .Take(5)
            .ToList();

        if (orderedHistory.Count == 0)
        {
            ShowEmptyHistory();
            return;
        }

        SetOptionalLabelVisible("EmptyHistoryLabel", false);
        SetOptionalLabelVisible("HistorySummaryLabel", false);

        var historyLayout = this.FindByName<VerticalStackLayout>("HistoryListLayout");

        if (historyLayout == null)
            return;

        historyLayout.Children.Clear();

        foreach (var item in orderedHistory)
        {
            var card = new Border
            {
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E9D5FF"),
                StrokeThickness = 1,
                Padding = new Thickness(18, 14),
                Margin = new Thickness(0, 0, 0, 12),
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = new CornerRadius(18)
                },
                Content = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    Children =
                    {
                        new VerticalStackLayout
                        {
                            Spacing = 5,
                            Children =
                            {
                                new Label
                                {
                                    Text = item.RecordedAt.ToString("dd MMM yyyy, HH:mm"),
                                    FontSize = 12,
                                    TextColor = Color.FromArgb("#8B5CF6")
                                },
                                new Label
                                {
                                    Text = $"{item.Bpm} BPM",
                                    FontSize = 24,
                                    FontAttributes = FontAttributes.Bold,
                                    TextColor = Color.FromArgb("#2E1065")
                                },
                                new Label
                                {
                                    Text = $"Rule-Based: {item.RuleStatus}",
                                    FontSize = 13,
                                    TextColor = Color.FromArgb("#6B7280")
                                },
                                new Label
                                {
                                    Text = $"Fuzzy: {item.ConditionLevel}",
                                    FontSize = 13,
                                    TextColor = Color.FromArgb("#6B7280")
                                },
                                new Label
                                {
                                    Text = $"ANN: {item.AnnStatus}",
                                    FontSize = 13,
                                    TextColor = Color.FromArgb("#6B7280")
                                }
                            }
                        }
                    }
                }
            };

            historyLayout.Children.Add(card);
        }
    }

    private void UpdateOptionalLabel(string labelName, string value)
    {
        var label = this.FindByName<Label>(labelName);

        if (label != null)
        {
            label.Text = value;
        }
    }

    private void SetOptionalLabelVisible(string labelName, bool isVisible)
    {
        var label = this.FindByName<Label>(labelName);

        if (label != null)
        {
            label.IsVisible = isVisible;
        }
    }
}