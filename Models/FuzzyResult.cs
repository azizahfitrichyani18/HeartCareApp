namespace HeartCareApp.Models;

public class FuzzyResult
{
    public string Status { get; set; } = string.Empty;
    public double Score { get; set; }
    public double LowMembership { get; set; }
    public double NormalMembership { get; set; }
    public double HighMembership { get; set; }
    public string Explanation { get; set; } = string.Empty;
}