namespace HeartCareApp.Models;

public sealed class FacePhotoAnalysisResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public int DetectedFaceCount { get; init; }
    public double Brightness { get; init; }
    public string TemplateBase64 { get; init; } = string.Empty;
    public int DescriptorLength { get; init; }
}

public sealed class FaceRecognitionResult
{
    public bool Success { get; init; }
    public bool IsMatch { get; init; }
    public double SimilarityScore { get; init; }
    public double RequiredScore { get; init; }
    public string Message { get; init; } = string.Empty;
    public int DetectedFaceCount { get; init; }
}
