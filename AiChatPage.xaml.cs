using HeartCareApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace HeartCareApp;

public partial class AiChatPage : ContentPage
{
    private readonly AiChatService _aiChatService;
    private CancellationTokenSource? _chatCts;

    public AiChatPage(AiChatService aiChatService)
    {
        InitializeComponent();
        _aiChatService = aiChatService;

        LoadPatientData();

        AddBotBubble(
            "Halo! Aku HeartCare AI. Aku bisa bantu jelaskan kondisi detak jantungmu berdasarkan data BPM, Rule-Based, Fuzzy, dan ANN yang tersedia.");
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadPatientData();
    }

    private void LoadPatientData()
    {
        BpmLabel.Text = Preferences.Get("latest_bpm", "-");
        RuleBasedLabel.Text = Preferences.Get("latest_rule_based", "-");
        FuzzyLabel.Text = Preferences.Get("latest_fuzzy", "-");
        AnnLabel.Text = Preferences.Get("latest_ann", "-");
    }

    private async void OnSendClicked(object sender, EventArgs e)
    {
        string userPrompt = UserInputEntry.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(userPrompt))
        {
            await DisplayAlert("Peringatan", "Masukkan pertanyaan terlebih dahulu.", "OK");
            return;
        }

        AddUserBubble(userPrompt);

        UserInputEntry.Text = "";
        SendButton.IsEnabled = false;
        StatusLabel.Text = "HeartCare AI sedang menjawab...";

        _chatCts?.Cancel();
        _chatCts?.Dispose();
        _chatCts = new CancellationTokenSource();

        try
        {
            string patientContext =
$"""
BPM: {BpmLabel.Text}
Rule-Based: {RuleBasedLabel.Text}
Fuzzy: {FuzzyLabel.Text}
ANN: {AnnLabel.Text}
""";

            string result = await _aiChatService.AskGeminiAsync(
                userPrompt,
                patientContext,
                _chatCts.Token);

            if (string.IsNullOrWhiteSpace(result))
            {
                result = "Maaf, aku belum bisa membaca jawaban AI. Coba kirim ulang pertanyaannya ya.";
            }

            AddBotBubble(result);
        }
        catch (Exception ex)
        {
            AddBotBubble($"Maaf, ada kendala saat memproses jawaban AI: {ex.Message}");
        }
        finally
        {
            StatusLabel.Text = "";
            SendButton.IsEnabled = true;
        }
    }

    private void AddUserBubble(string message)
    {
        AddChatBubble("Kamu", message, true);
    }

    private void AddBotBubble(string message)
    {
        AddChatBubble("HeartCare AI", message, false);
    }

    private async void AddChatBubble(string senderName, string message, bool isUser)
    {
        message = CleanMessage(message);

        var senderLabel = new Label
        {
            Text = senderName,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = isUser ? Color.FromArgb("#DC2626") : Color.FromArgb("#64748B"),
            HorizontalOptions = isUser ? LayoutOptions.End : LayoutOptions.Start
        };

        var messageLabel = new Label
        {
            Text = message,
            FontSize = 15,
            TextColor = isUser ? Colors.White : Color.FromArgb("#1E293B"),
            LineBreakMode = LineBreakMode.WordWrap
        };

        var bubble = new Border
        {
            BackgroundColor = isUser ? Color.FromArgb("#DC2626") : Color.FromArgb("#F1F5F9"),
            Stroke = isUser ? Color.FromArgb("#DC2626") : Color.FromArgb("#E2E8F0"),
            StrokeThickness = 1,
            Padding = new Thickness(15, 11),
            MaximumWidthRequest = 680,
            StrokeShape = new RoundRectangle
            {
                CornerRadius = new CornerRadius(
                    isUser ? 18 : 6,
                    isUser ? 6 : 18,
                    18,
                    18)
            },
            Content = messageLabel
        };

        var bubbleStack = new VerticalStackLayout
        {
            Spacing = 4,
            MaximumWidthRequest = 720,
            HorizontalOptions = isUser ? LayoutOptions.End : LayoutOptions.Start
        };

        bubbleStack.Children.Add(senderLabel);
        bubbleStack.Children.Add(bubble);

        var wrapper = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Star }
            },
            Padding = new Thickness(8, 4),
            HorizontalOptions = LayoutOptions.Fill
        };

        bubbleStack.HorizontalOptions = isUser ? LayoutOptions.End : LayoutOptions.Start;
        wrapper.Children.Add(bubbleStack);

        ChatMessagesLayout.Children.Add(wrapper);

        await Task.Delay(100);
        await ChatScrollView.ScrollToAsync(ChatMessagesLayout, ScrollToPosition.End, true);
    }

    private string CleanMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "Maaf, aku belum bisa memberikan jawaban.";

        return message
            .Replace("**", "")
            .Replace("###", "")
            .Replace("##", "")
            .Replace("* ", "- ")
            .Trim();
    }
}