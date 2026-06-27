using HeartCareApp.Models;

namespace HeartCareApp.Services;

public static class SensorService
{
    private static readonly Random Random = new();
    private static readonly List<BpmRecord> Records = new()
    {
        new BpmRecord { Username = "pasien", Bpm = 78, Status = "Normal", RecordedAt = DateTime.Now.AddMinutes(-30), SensorConnected = true },
        new BpmRecord { Username = "pasien", Bpm = 105, Status = "Indikasi Takikardia", RecordedAt = DateTime.Now.AddHours(-2), SensorConnected = true },
        new BpmRecord { Username = "pasien", Bpm = 58, Status = "Indikasi Bradikardia", RecordedAt = DateTime.Now.AddDays(-1), SensorConnected = true }
    };

    public static bool IsSensorConnected { get; private set; } = true;

    public static BpmRecord GenerateReading(string username, int age)
    {
        var bpm = Random.Next(55, 111);
        var status = BpmClassifier.Classify(bpm, age);
        var record = new BpmRecord
        {
            Username = username,
            Bpm = bpm,
            Status = status,
            RecordedAt = DateTime.Now,
            SensorConnected = IsSensorConnected
        };

        Records.Insert(0, record);
        return record;
    }

    public static BpmRecord? GetLatestRecord(string username)
    {
        return Records
            .Where(r => r.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.RecordedAt)
            .FirstOrDefault();
    }

    public static IReadOnlyList<BpmRecord> GetRecords(string username)
    {
        return Records
            .Where(r => r.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.RecordedAt)
            .Take(10)
            .ToList();
    }

    public static IReadOnlyList<BpmRecord> GetAllLatestPatientRecords()
    {
        return AuthService.GetUsers()
            .Where(u => u.Role == "Pasien")
            .Select(u => GetLatestRecord(u.Username) ?? new BpmRecord
            {
                Username = u.Username,
                Bpm = 0,
                Status = "Belum ada data",
                SensorConnected = false,
                RecordedAt = DateTime.Now
            })
            .ToList();
    }

    public static void SetSensorConnection(bool connected)
    {
        IsSensorConnected = connected;
    }
}
