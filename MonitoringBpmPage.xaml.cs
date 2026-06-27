using HeartCareApp.Models;
using HeartCareApp.Services;

namespace HeartCareApp;

public partial class MonitoringBpmPage : ContentPage
{
    private readonly MonitoringHistoryService _historyService = new MonitoringHistoryService();

    public MonitoringBpmPage()
    {
        InitializeComponent();
    }

    private async void OnTakeBpmClicked(object sender, EventArgs e)
    {
        await ProcessMonitoringAsync();
    }

    private async void OnStartMonitoringClicked(object sender, EventArgs e)
    {
        await ProcessMonitoringAsync();
    }

    private async void OnMonitoringClicked(object sender, EventArgs e)
    {
        await ProcessMonitoringAsync();
    }

    private async void OnSimulateClicked(object sender, EventArgs e)
    {
        await ProcessMonitoringAsync();
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        await ProcessMonitoringAsync();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        await ProcessMonitoringAsync();
    }

    private async Task ProcessMonitoringAsync()
    {
        Random random = new Random();

        int bpm = random.Next(65, 125);

        string ruleStatus = GetRuleStatus(bpm);
        string conditionLevel = GetConditionLevel(bpm);
        string annStatus = GetAnnStatus(bpm);
        double annConfidence = GetAnnConfidence(bpm);
        string activity = "Simulasi Monitoring BPM";
        string explanation = GetExplanation(bpm);

        string username = GetCurrentUsername();

        var historyItem = new MonitoringHistoryItem
        {
            Username = username,
            Bpm = bpm,
            RuleStatus = ruleStatus,
            ConditionLevel = conditionLevel,
            AnnStatus = annStatus,
            AnnConfidence = annConfidence,
            Activity = activity,
            Explanation = explanation,
            RecordedAt = DateTime.Now
        };

        await _historyService.AddHistoryAsync(historyItem);

        Preferences.Set("latest_bpm", bpm.ToString());
        Preferences.Set("latest_rule_based", ruleStatus);
        Preferences.Set("latest_fuzzy", conditionLevel);
        Preferences.Set("latest_ann", annStatus);
        Preferences.Set("latest_monitoring_time", historyItem.RecordedAt.ToString("dd MMM yyyy, HH:mm"));

        UpdateMonitoringLabels(historyItem);
    }

    private string GetRuleStatus(int bpm)
    {
        if (bpm < 60)
            return "Bradikardia";

        if (bpm <= 100)
            return "Normal";

        return "Takikardia";
    }

    private string GetConditionLevel(int bpm)
    {
        if (bpm < 60)
            return "Perlu Waspada";

        if (bpm <= 100)
            return "Aman";

        if (bpm <= 120)
            return "Waspada";

        return "Risiko Tinggi";
    }

    private string GetAnnStatus(int bpm)
    {
        if (bpm >= 60 && bpm <= 100)
            return "Normal";

        return "Tidak Normal";
    }

    private double GetAnnConfidence(int bpm)
    {
        if (bpm >= 60 && bpm <= 100)
            return 0.92;

        if (bpm <= 120)
            return 0.86;

        return 0.91;
    }

    private string GetExplanation(int bpm)
    {
        if (bpm >= 60 && bpm <= 100)
        {
            return "Detak jantung berada pada rentang normal untuk kondisi istirahat orang dewasa.";
        }

        if (bpm > 100 && bpm <= 120)
        {
            return "Detak jantung berada di atas rentang normal. Kondisi ini dapat dipengaruhi aktivitas, stres, cemas, atau kelelahan. Disarankan istirahat dan cek ulang.";
        }

        if (bpm > 120)
        {
            return "Detak jantung cukup tinggi dan perlu diperhatikan. Jika disertai nyeri dada, sesak, pusing, atau lemas, segera konsultasi ke tenaga medis.";
        }

        return "Detak jantung berada di bawah rentang normal. Jika disertai pusing, lemas, atau hampir pingsan, segera konsultasi ke tenaga medis.";
    }

    private void UpdateMonitoringLabels(MonitoringHistoryItem item)
    {
        UpdateOptionalLabel("BpmValueLabel", $"{item.Bpm} BPM");
        UpdateOptionalLabel("LatestBpmLabel", $"{item.Bpm} BPM");
        UpdateOptionalLabel("BpmLabel", item.Bpm.ToString());
        UpdateOptionalLabel("CurrentBpmLabel", $"{item.Bpm} BPM");
        UpdateOptionalLabel("ResultBpmLabel", $"{item.Bpm} BPM");

        UpdateOptionalLabel("RuleBasedValueLabel", item.RuleStatus);
        UpdateOptionalLabel("RuleBasedLabel", item.RuleStatus);
        UpdateOptionalLabel("RuleStatusLabel", item.RuleStatus);

        UpdateOptionalLabel("FuzzyValueLabel", item.ConditionLevel);
        UpdateOptionalLabel("FuzzyLabel", item.ConditionLevel);
        UpdateOptionalLabel("ConditionLevelLabel", item.ConditionLevel);

        UpdateOptionalLabel("AnnValueLabel", item.AnnStatus);
        UpdateOptionalLabel("AnnLabel", item.AnnStatus);
        UpdateOptionalLabel("AnnStatusLabel", item.AnnStatus);

        UpdateOptionalLabel("AnnConfidenceLabel", $"{item.AnnConfidence:P0}");
        UpdateOptionalLabel("ActivityLabel", item.Activity);
        UpdateOptionalLabel("ExplanationLabel", item.Explanation);
        UpdateOptionalLabel("RecordedAtLabel", item.RecordedAt.ToString("dd MMM yyyy, HH:mm"));

        UpdateOptionalLabel("SensorStatusLabel", "Connected");
        UpdateOptionalLabel("StatusValueLabel", item.ConditionLevel);
        UpdateOptionalLabel("RiskStatusLabel", item.ConditionLevel);
    }

    private void UpdateOptionalLabel(string labelName, string value)
    {
        var label = this.FindByName<Label>(labelName);

        if (label != null)
        {
            label.Text = value;
        }
    }

    private string GetCurrentUsername()
    {
        string username = Preferences.Get("current_username", "");

        if (string.IsNullOrWhiteSpace(username))
            username = Preferences.Get("logged_in_username", "");

        if (string.IsNullOrWhiteSpace(username))
            username = Preferences.Get("username", "");

        if (string.IsNullOrWhiteSpace(username))
            username = "default_user";

        return username;
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnDashboardClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnHistoryClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}