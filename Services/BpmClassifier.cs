namespace HeartCareApp.Services;

public static class BpmClassifier
{
    public static string Classify(int bpm, int age)
    {
        if (age < 18)
            return "Di luar cakupan";

        if (bpm < 60)
            return "Indikasi Bradikardia";

        if (bpm > 100)
            return "Indikasi Takikardia";

        return "Normal";
    }

    public static string GetExplanation(int bpm, int age)
    {
        if (age < 18)
            return "Klasifikasi BPM pada aplikasi ini difokuskan untuk pengguna dewasa atau 18 tahun ke atas.";

        return Classify(bpm, age) switch
        {
            "Normal" => "Detak jantung berada pada rentang umum orang dewasa saat istirahat.",
            "Indikasi Bradikardia" => "BPM berada di bawah 60. Silakan ukur ulang saat tubuh benar-benar istirahat.",
            "Indikasi Takikardia" => "BPM berada di atas 100. Silakan ukur ulang saat tubuh benar-benar istirahat.",
            _ => "Data belum dapat diklasifikasikan."
        };
    }

    public static Color GetStatusColor(string status)
    {
        return status switch
        {
            "Normal" => Color.FromArgb("#16A34A"),
            "Indikasi Takikardia" => Color.FromArgb("#E96D6D"),
            "Indikasi Bradikardia" => Color.FromArgb("#8B5CF6"),
            _ => Color.FromArgb("#7C7197")
        };
    }
}
