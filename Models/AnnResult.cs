namespace HeartCareApp.Models;

public class AnnResult
{
    public string Status { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public double BradycardiaScore { get; set; }
    public double NormalScore { get; set; }
    public double TachycardiaScore { get; set; }
}