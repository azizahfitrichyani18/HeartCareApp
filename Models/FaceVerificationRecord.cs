using SQLite;

namespace HeartCareApp.Models;

[Table("FaceVerificationRecords")]
public class FaceVerificationRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public string Username { get; set; } = string.Empty;

    public string RegisteredFacePath { get; set; } = string.Empty;

    public string VerificationPhotoPath { get; set; } = string.Empty;

    public string Result { get; set; } = string.Empty;

    public double SimilarityScore { get; set; }

    public double RequiredScore { get; set; }

    public bool IsMatch { get; set; }

    public string Details { get; set; } = string.Empty;

    public DateTime VerifiedAt { get; set; } = DateTime.Now;
}
