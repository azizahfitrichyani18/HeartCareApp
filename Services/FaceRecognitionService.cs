using HeartCareApp.Models;
using Microsoft.Maui.Storage;
using OpenCvSharp;
using CvRect = OpenCvSharp.Rect;

namespace HeartCareApp.Services;

public static class FaceRecognitionService
{
    private const string CascadeFileName = "haarcascade_frontalface_default.xml";
    private const int NormalizedFaceSize = 160;
    private const int GridCount = 8;
    private const int HistogramBins = 256;
    private static readonly SemaphoreSlim CascadeFileLock = new(1, 1);

    // Skor ini adalah skor kemiripan fitur, bukan persentase kepastian medis.
    public const double RequiredSimilarityScore = 65.0;

    public static async Task<FacePhotoAnalysisResult> AnalyzeAndCreateTemplateAsync(
        string photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) || !File.Exists(photoPath))
        {
            return new FacePhotoAnalysisResult
            {
                Success = false,
                Message = "File foto wajah tidak ditemukan."
            };
        }

        try
        {
            string cascadePath = await EnsureCascadeFileAsync();

            PhotoFeatureData featureData = await Task.Run(() =>
                ExtractPhotoFeatures(photoPath, cascadePath));

            if (!featureData.Success || featureData.Descriptor == null)
            {
                return new FacePhotoAnalysisResult
                {
                    Success = false,
                    Message = featureData.Message,
                    DetectedFaceCount = featureData.DetectedFaceCount,
                    Brightness = featureData.Brightness
                };
            }

            return new FacePhotoAnalysisResult
            {
                Success = true,
                Message = "Satu wajah terdeteksi dan template biometrik berhasil dibuat.",
                DetectedFaceCount = featureData.DetectedFaceCount,
                Brightness = featureData.Brightness,
                TemplateBase64 = EncodeDescriptor(featureData.Descriptor),
                DescriptorLength = featureData.Descriptor.Length
            };
        }
        catch (Exception ex)
        {
            return new FacePhotoAnalysisResult
            {
                Success = false,
                Message = $"Analisis wajah gagal: {ex.Message}"
            };
        }
    }

    public static async Task<FaceRecognitionResult> ComparePhotoToTemplateAsync(
        string verificationPhotoPath,
        string registeredTemplateBase64)
    {
        if (string.IsNullOrWhiteSpace(registeredTemplateBase64))
        {
            return new FaceRecognitionResult
            {
                Success = false,
                IsMatch = false,
                RequiredScore = RequiredSimilarityScore,
                Message = "Template biometrik wajah belum tersedia."
            };
        }

        if (string.IsNullOrWhiteSpace(verificationPhotoPath) ||
            !File.Exists(verificationPhotoPath))
        {
            return new FaceRecognitionResult
            {
                Success = false,
                IsMatch = false,
                RequiredScore = RequiredSimilarityScore,
                Message = "Foto verifikasi tidak ditemukan."
            };
        }

        try
        {
            float[] registeredDescriptor = DecodeDescriptor(registeredTemplateBase64);
            string cascadePath = await EnsureCascadeFileAsync();

            PhotoFeatureData verificationData = await Task.Run(() =>
                ExtractPhotoFeatures(verificationPhotoPath, cascadePath));

            if (!verificationData.Success || verificationData.Descriptor == null)
            {
                return new FaceRecognitionResult
                {
                    Success = false,
                    IsMatch = false,
                    SimilarityScore = 0,
                    RequiredScore = RequiredSimilarityScore,
                    DetectedFaceCount = verificationData.DetectedFaceCount,
                    Message = verificationData.Message
                };
            }

            double normalScore = CalculateSimilarityScore(
                registeredDescriptor,
                verificationData.Descriptor);

            double flippedScore = verificationData.FlippedDescriptor == null
                ? normalScore
                : CalculateSimilarityScore(
                    registeredDescriptor,
                    verificationData.FlippedDescriptor);

            double finalScore = Math.Round(
                Math.Max(normalScore, flippedScore),
                2);

            bool isMatch = finalScore >= RequiredSimilarityScore;

            return new FaceRecognitionResult
            {
                Success = true,
                IsMatch = isMatch,
                SimilarityScore = finalScore,
                RequiredScore = RequiredSimilarityScore,
                DetectedFaceCount = verificationData.DetectedFaceCount,
                Message = isMatch
                    ? "Fitur wajah cocok dengan template wajah yang terdaftar."
                    : "Fitur wajah tidak cocok dengan template wajah yang terdaftar."
            };
        }
        catch (Exception ex)
        {
            return new FaceRecognitionResult
            {
                Success = false,
                IsMatch = false,
                SimilarityScore = 0,
                RequiredScore = RequiredSimilarityScore,
                Message = $"Perbandingan wajah gagal: {ex.Message}"
            };
        }
    }

    private static PhotoFeatureData ExtractPhotoFeatures(
        string photoPath,
        string cascadePath)
    {
        using Mat source = Cv2.ImRead(photoPath, ImreadModes.Color);

        if (source.Empty())
        {
            return PhotoFeatureData.Failed(
                "Foto tidak dapat dibaca.",
                0,
                0);
        }

        using CascadeClassifier classifier = new(cascadePath);

        if (classifier.Empty())
        {
            return PhotoFeatureData.Failed(
                "Model pendeteksi wajah tidak dapat dimuat.",
                0,
                0);
        }

        using Mat grayImage = new();
        Cv2.CvtColor(
            source,
            grayImage,
            ColorConversionCodes.BGR2GRAY);

        using Mat detectionImage = new();
        Cv2.EqualizeHist(grayImage, detectionImage);

        CvRect[] faces = classifier.DetectMultiScale(
            detectionImage,
            scaleFactor: 1.1,
            minNeighbors: 5,
            flags: HaarDetectionTypes.ScaleImage,
            minSize: new OpenCvSharp.Size(80, 80));

        if (faces.Length == 0)
        {
            return PhotoFeatureData.Failed(
                "Wajah tidak terdeteksi. Pastikan wajah menghadap kamera, tidak tertutup, dan pencahayaan cukup.",
                0,
                0);
        }

        CvRect largestFace = faces
            .OrderByDescending(face => face.Width * face.Height)
            .First();

        CvRect expandedFace = ExpandAndClampFace(
            largestFace,
            grayImage.Width,
            grayImage.Height);

        using Mat faceRegion = new(grayImage, expandedFace);

        double brightness = Cv2.Mean(faceRegion).Val0;
        double faceAreaRatio =
            (largestFace.Width * largestFace.Height) /
            (double)(grayImage.Width * grayImage.Height);

        if (faces.Length != 1)
        {
            return PhotoFeatureData.Failed(
                "Terdeteksi lebih dari satu wajah. Pastikan hanya satu orang berada di depan kamera.",
                faces.Length,
                brightness);
        }

        if (faceAreaRatio < 0.06)
        {
            return PhotoFeatureData.Failed(
                "Wajah terlalu jauh dari kamera. Dekatkan wajah dan ambil foto ulang.",
                faces.Length,
                brightness);
        }

        if (brightness < 40 || brightness > 220)
        {
            return PhotoFeatureData.Failed(
                "Pencahayaan wajah terlalu gelap atau terlalu terang. Atur pencahayaan lalu ambil foto ulang.",
                faces.Length,
                brightness);
        }

        using Mat resizedFace = new();
        Cv2.Resize(
            faceRegion,
            resizedFace,
            new OpenCvSharp.Size(NormalizedFaceSize, NormalizedFaceSize),
            0,
            0,
            InterpolationFlags.Cubic);

        using Mat normalizedFace = new();
        Cv2.EqualizeHist(resizedFace, normalizedFace);

        using Mat smoothedFace = new();
        Cv2.GaussianBlur(
            normalizedFace,
            smoothedFace,
            new OpenCvSharp.Size(3, 3),
            0);

        float[] descriptor = BuildLbpDescriptor(
            smoothedFace,
            mirrorHorizontally: false);

        float[] flippedDescriptor = BuildLbpDescriptor(
            smoothedFace,
            mirrorHorizontally: true);

        return new PhotoFeatureData
        {
            Success = true,
            Message = "Wajah berhasil dianalisis.",
            DetectedFaceCount = faces.Length,
            Brightness = brightness,
            Descriptor = descriptor,
            FlippedDescriptor = flippedDescriptor
        };
    }

    private static CvRect ExpandAndClampFace(
        CvRect face,
        int imageWidth,
        int imageHeight)
    {
        int horizontalMargin = (int)(face.Width * 0.15);
        int verticalMargin = (int)(face.Height * 0.20);

        int x = Math.Max(0, face.X - horizontalMargin);
        int y = Math.Max(0, face.Y - verticalMargin);
        int right = Math.Min(
            imageWidth,
            face.X + face.Width + horizontalMargin);
        int bottom = Math.Min(
            imageHeight,
            face.Y + face.Height + verticalMargin);

        return new CvRect(
            x,
            y,
            Math.Max(1, right - x),
            Math.Max(1, bottom - y));
    }

    private static float[] BuildLbpDescriptor(
        Mat faceImage,
        bool mirrorHorizontally)
    {
        int descriptorLength = GridCount * GridCount * HistogramBins;
        float[] descriptor = new float[descriptorLength];

        int cellWidth = faceImage.Width / GridCount;
        int cellHeight = faceImage.Height / GridCount;

        for (int gridY = 0; gridY < GridCount; gridY++)
        {
            for (int gridX = 0; gridX < GridCount; gridX++)
            {
                int histogramOffset =
                    (gridY * GridCount + gridX) * HistogramBins;

                int startX = Math.Max(1, gridX * cellWidth);
                int endX = Math.Min(
                    faceImage.Width - 1,
                    (gridX + 1) * cellWidth);

                int startY = Math.Max(1, gridY * cellHeight);
                int endY = Math.Min(
                    faceImage.Height - 1,
                    (gridY + 1) * cellHeight);

                int sampleCount = 0;

                for (int y = startY; y < endY; y++)
                {
                    for (int x = startX; x < endX; x++)
                    {
                        byte center = GetPixel(
                            faceImage,
                            y,
                            x,
                            mirrorHorizontally);
                        int code = 0;

                        if (GetPixel(faceImage, y - 1, x - 1, mirrorHorizontally) >= center) code |= 1;
                        if (GetPixel(faceImage, y - 1, x, mirrorHorizontally) >= center) code |= 2;
                        if (GetPixel(faceImage, y - 1, x + 1, mirrorHorizontally) >= center) code |= 4;
                        if (GetPixel(faceImage, y, x + 1, mirrorHorizontally) >= center) code |= 8;
                        if (GetPixel(faceImage, y + 1, x + 1, mirrorHorizontally) >= center) code |= 16;
                        if (GetPixel(faceImage, y + 1, x, mirrorHorizontally) >= center) code |= 32;
                        if (GetPixel(faceImage, y + 1, x - 1, mirrorHorizontally) >= center) code |= 64;
                        if (GetPixel(faceImage, y, x - 1, mirrorHorizontally) >= center) code |= 128;

                        descriptor[histogramOffset + code]++;
                        sampleCount++;
                    }
                }

                if (sampleCount <= 0)
                    continue;

                for (int bin = 0; bin < HistogramBins; bin++)
                {
                    descriptor[histogramOffset + bin] /= sampleCount;
                }
            }
        }

        return descriptor;
    }


    private static byte GetPixel(
        Mat image,
        int y,
        int x,
        bool mirrorHorizontally)
    {
        int effectiveX = mirrorHorizontally
            ? image.Width - 1 - x
            : x;

        return image.At<byte>(y, effectiveX);
    }

    private static double CalculateSimilarityScore(
        float[] registeredDescriptor,
        float[] verificationDescriptor)
    {
        if (registeredDescriptor.Length != verificationDescriptor.Length)
            throw new InvalidOperationException("Ukuran template wajah tidak sesuai.");

        double chiSquareSum = 0;

        for (int index = 0; index < registeredDescriptor.Length; index++)
        {
            double first = registeredDescriptor[index];
            double second = verificationDescriptor[index];
            double denominator = first + second;

            if (denominator <= 0.0000001)
                continue;

            double difference = first - second;
            chiSquareSum += (difference * difference) / denominator;
        }

        double averageDistance =
            0.5 * chiSquareSum / (GridCount * GridCount);

        double similarity = Math.Exp(-2.2 * averageDistance) * 100.0;
        return Math.Clamp(similarity, 0, 100);
    }

    private static string EncodeDescriptor(float[] descriptor)
    {
        byte[] bytes = new byte[descriptor.Length * sizeof(float)];
        Buffer.BlockCopy(descriptor, 0, bytes, 0, bytes.Length);
        return Convert.ToBase64String(bytes);
    }

    private static float[] DecodeDescriptor(string encodedDescriptor)
    {
        byte[] bytes = Convert.FromBase64String(encodedDescriptor);

        if (bytes.Length == 0 || bytes.Length % sizeof(float) != 0)
            throw new InvalidOperationException("Template biometrik rusak.");

        float[] descriptor = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, descriptor, 0, bytes.Length);
        return descriptor;
    }

    private static async Task<string> EnsureCascadeFileAsync()
    {
        string destinationPath = Path.Combine(
            FileSystem.AppDataDirectory,
            CascadeFileName);

        if (File.Exists(destinationPath) &&
            new FileInfo(destinationPath).Length > 0)
        {
            return destinationPath;
        }

        await CascadeFileLock.WaitAsync();

        try
        {
            if (File.Exists(destinationPath) &&
                new FileInfo(destinationPath).Length > 0)
            {
                return destinationPath;
            }

            Directory.CreateDirectory(FileSystem.AppDataDirectory);

            await using Stream source =
                await FileSystem.OpenAppPackageFileAsync(CascadeFileName);

            await using FileStream destination = new(
                destinationPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None);

            await source.CopyToAsync(destination);
            await destination.FlushAsync();

            return destinationPath;
        }
        finally
        {
            CascadeFileLock.Release();
        }
    }

    private sealed class PhotoFeatureData
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public int DetectedFaceCount { get; init; }
        public double Brightness { get; init; }
        public float[]? Descriptor { get; init; }
        public float[]? FlippedDescriptor { get; init; }

        public static PhotoFeatureData Failed(
            string message,
            int detectedFaceCount,
            double brightness)
        {
            return new PhotoFeatureData
            {
                Success = false,
                Message = message,
                DetectedFaceCount = detectedFaceCount,
                Brightness = brightness
            };
        }
    }
}
