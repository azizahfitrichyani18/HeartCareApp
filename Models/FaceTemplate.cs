using SQLite;

namespace HeartCareApp.Models;

[Table("FaceTemplates")]
public class FaceTemplate
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Name = "IX_FaceTemplates_UserId", Unique = true)]
    public int UserId { get; set; }

    [Indexed]
    public string Username { get; set; } = string.Empty;

    public string Algorithm { get; set; } = "LBPH-Grid-8x8-v1";

    public string DescriptorBase64 { get; set; } = string.Empty;

    public int DescriptorLength { get; set; }

    public string SourcePhotoPath { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
