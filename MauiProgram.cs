using Microsoft.Extensions.Logging;
using HeartCareApp.Services;

namespace HeartCareApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // HTTP CLIENT UNTUK GEMINI API
        builder.Services.AddSingleton(new HttpClient
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/"),
            Timeout = TimeSpan.FromSeconds(30)
        });

        // SERVICES
        builder.Services.AddSingleton<AiChatService>();
        builder.Services.AddSingleton<MonitoringHistoryService>();

        // PAGES
        builder.Services.AddTransient<AiChatPage>();
        builder.Services.AddTransient<PatientDashboardPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}