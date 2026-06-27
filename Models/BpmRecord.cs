namespace HeartCareApp.Models;

public class BpmRecord
{
    public string Username { get; set; } = string.Empty;
    public int Bpm { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.Now;
    public bool SensorConnected { get; set; } = true;
}
