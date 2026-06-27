using SQLite;

namespace HeartCareApp.Models;

[Table("MonitoringHistoryItem")]
public class MonitoringHistoryItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int UserId { get; set; }

    [Indexed]
    public string Username { get; set; } = string.Empty;

    public int Bpm { get; set; }

    public string RuleStatus { get; set; } = string.Empty;

    public string ConditionLevel { get; set; } = string.Empty;

    public string AnnStatus { get; set; } = string.Empty;

    public double AnnConfidence { get; set; }

    public string Activity { get; set; } = string.Empty;

    public string Explanation { get; set; } = string.Empty;

    public DateTime RecordedAt { get; set; } = DateTime.Now;
}
