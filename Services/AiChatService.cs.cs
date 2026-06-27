using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HeartCareApp.Services;

public class AiChatService
{
    private readonly HttpClient _httpClient;

    // GANTI DENGAN API KEY GEMINI KAMU
    private const string ApiKey = AppSecrets.GeminiApiKey;

    private const string ModelName = "gemini-2.5-flash";

    public AiChatService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> AskGeminiAsync(
        string userPrompt,
        string patientContext,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            timeoutCts.Token);

        string endpoint = $"v1beta/models/{ModelName}:generateContent?key={ApiKey}";

        string finalPrompt =
$"""
Kamu adalah HeartCare AI, asisten kesehatan digital untuk aplikasi pemantauan detak jantung.

Data pasien terbaru:
{patientContext}

Pertanyaan pasien:
{userPrompt}

Aturan jawaban:
Jawab dalam bahasa Indonesia yang natural, hangat, dan mudah dipahami.
Jangan pakai markdown, jangan pakai tanda bintang, jangan pakai JSON.
Jangan memberi diagnosis pasti.
Jangan menakut-nakuti pasien.
Jawaban harus selesai, tidak boleh menggantung.
Kalau pertanyaan pasien pendek seperti "halo", "kenapa", "apa", atau "iya", tetap jawab berdasarkan data pasien terbaru.

Format jawaban:
Paragraf 1: jelaskan kondisi dari BPM dan status sistem.
Paragraf 2: beri saran ringan yang aman dilakukan pasien.
Paragraf 3: beri peringatan kapan harus konsultasi ke tenaga medis.

Gunakan maksimal 3 paragraf pendek.
""";

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = finalPrompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.55,
                maxOutputTokens = 1000
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload)
        };

        try
        {
            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                linkedCts.Token
            ).ConfigureAwait(false);

            string responseText = await response.Content
                .ReadAsStringAsync(linkedCts.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return ConvertGeminiErrorToFriendlyText(responseText);
            }

            using var jsonDoc = JsonDocument.Parse(responseText);
            var root = jsonDoc.RootElement;

            if (root.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0 &&
                candidates[0].TryGetProperty("content", out var content) &&
                content.TryGetProperty("parts", out var parts) &&
                parts.GetArrayLength() > 0 &&
                parts[0].TryGetProperty("text", out var textElement))
            {
                string result = textElement.GetString() ?? "";

                result = CleanResult(result);

                if (IsIncompleteAnswer(result))
                {
                    return BuildLocalHeartCareAnswer(patientContext);
                }

                return result;
            }

            return BuildLocalHeartCareAnswer(patientContext);
        }
        catch (OperationCanceledException)
        {
            return BuildLocalHeartCareAnswer(patientContext);
        }
        catch (HttpRequestException)
        {
            return BuildLocalHeartCareAnswer(patientContext);
        }
        catch
        {
            return BuildLocalHeartCareAnswer(patientContext);
        }
    }

    private string CleanResult(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        return text
            .Replace("**", "")
            .Replace("###", "")
            .Replace("##", "")
            .Replace("* ", "- ")
            .Trim();
    }

    private bool IsIncompleteAnswer(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return true;

        if (text.Length < 120)
            return true;

        string trimmed = text.Trim();

        if (!trimmed.EndsWith(".") &&
            !trimmed.EndsWith("!") &&
            !trimmed.EndsWith("?"))
            return true;

        string lower = trimmed.ToLower();

        if (lower.EndsWith("dari data yang kami terima") ||
            lower.EndsWith("berdasarkan data yang tersedia") ||
            lower.EndsWith("saat ini") ||
            lower.EndsWith("menunjukkan bahwa"))
            return true;

        return false;
    }

    private string BuildLocalHeartCareAnswer(string patientContext)
    {
        int bpm = ExtractBpm(patientContext);
        string rule = ExtractValue(patientContext, "Rule-Based");
        string fuzzy = ExtractValue(patientContext, "Fuzzy");
        string ann = ExtractValue(patientContext, "ANN");

        if (bpm <= 0)
        {
            return "Aku belum bisa membaca data BPM kamu dengan jelas. Coba lakukan monitoring ulang dulu, lalu tanyakan lagi ke HeartCare AI agar aku bisa bantu menjelaskan kondisinya dengan lebih tepat.";
        }

        string kondisi;
        string saran;

        if (bpm < 60)
        {
            kondisi = $"Dari data terbaru, BPM kamu berada di angka {bpm}. Angka ini cenderung lebih rendah dari rentang normal orang dewasa saat istirahat, sehingga sistem HeartCare menandainya sebagai kondisi yang perlu diperhatikan.";
            saran = "Coba duduk atau berbaring dengan nyaman, jangan langsung berdiri terlalu cepat, dan cek ulang BPM kamu beberapa menit lagi.";
        }
        else if (bpm <= 100)
        {
            kondisi = $"Dari data terbaru, BPM kamu berada di angka {bpm}. Ini masih termasuk rentang normal untuk orang dewasa saat istirahat. Status Rule-Based kamu {rule}, Fuzzy {fuzzy}, dan ANN {ann}, jadi secara umum kondisinya terlihat cukup aman.";
            saran = "Tetap jaga kondisi tubuh, cukup minum, istirahat, dan lakukan monitoring ulang kalau kamu merasa tidak nyaman.";
        }
        else if (bpm <= 120)
        {
            kondisi = $"Dari data terbaru, BPM kamu berada di angka {bpm}. Angka ini lebih tinggi dari rentang normal saat istirahat, sehingga statusnya terbaca {rule}, Fuzzy {fuzzy}, dan ANN {ann}. Jadi kondisimu lebih baik dianggap perlu waspada dulu.";
            saran = "Coba istirahat, tarik napas pelan, minum air, dan cek ulang BPM setelah beberapa menit. Detak jantung bisa naik karena aktivitas, cemas, kurang tidur, stres, atau kelelahan.";
        }
        else
        {
            kondisi = $"Dari data terbaru, BPM kamu berada di angka {bpm}. Ini cukup tinggi untuk kondisi istirahat, dan sistem HeartCare menandainya sebagai {rule}, Fuzzy {fuzzy}, serta ANN {ann}. Kondisi ini perlu diperhatikan dengan lebih serius.";
            saran = "Segera istirahat, hindari aktivitas berat, atur napas perlahan, dan cek ulang BPM. Kalau angkanya tetap tinggi, sebaiknya jangan diabaikan.";
        }

        string warning = "Kalau kamu merasakan nyeri dada, sesak napas, pusing berat, lemas, keringat dingin, atau detak jantung terasa sangat tidak nyaman, sebaiknya segera konsultasi ke tenaga medis. HeartCare hanya membantu membaca data awal, bukan menggantikan diagnosis dokter.";

        return $"{kondisi}\n\n{saran}\n\n{warning}";
    }

    private int ExtractBpm(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        var match = Regex.Match(text, @"BPM\s*:\s*(\d+)", RegexOptions.IgnoreCase);

        if (match.Success && int.TryParse(match.Groups[1].Value, out int bpm))
            return bpm;

        return 0;
    }

    private string ExtractValue(string text, string key)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "-";

        var match = Regex.Match(text, key + @"\s*:\s*(.+)", RegexOptions.IgnoreCase);

        if (match.Success)
            return match.Groups[1].Value.Trim();

        return "-";
    }

    private string ConvertGeminiErrorToFriendlyText(string responseText)
    {
        if (responseText.Contains("API_KEY_INVALID", StringComparison.OrdinalIgnoreCase) ||
            responseText.Contains("API key not valid", StringComparison.OrdinalIgnoreCase))
        {
            return "API key Gemini belum valid. Cek lagi API key di file AppSecrets.cs ya.";
        }

        if (responseText.Contains("PERMISSION_DENIED", StringComparison.OrdinalIgnoreCase))
        {
            return "Akses ke Gemini masih ditolak. Pastikan API key sudah aktif dan bisa digunakan.";
        }

        if (responseText.Contains("NOT_FOUND", StringComparison.OrdinalIgnoreCase) ||
            responseText.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            return "Model AI belum ditemukan. Pastikan ModelName memakai gemini-2.5-flash.";
        }

        if (responseText.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase))
        {
            return "Kuota Gemini API sedang habis atau terlalu banyak request. Coba lagi nanti ya.";
        }

        return BuildLocalHeartCareAnswer("");
    }
}