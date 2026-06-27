using HeartCareApp.Models;
using HeartCareApp.Services;

namespace HeartCareApp;

public partial class FaceVerificationPage : ContentPage
{
    private string? _verificationPhotoPath;
    private string _username = string.Empty;
    private string _role = "Patient";

    public FaceVerificationPage()
    {
        InitializeComponent();
        LoadUserInfo();
    }

    private void LoadUserInfo()
    {
        User? currentUser = AuthService.GetCurrentUser();

        _username = currentUser?.Username ??
            Preferences.Get("current_username", string.Empty);

        if (string.IsNullOrWhiteSpace(_username))
            _username = Preferences.Get("logged_in_username", string.Empty);

        if (string.IsNullOrWhiteSpace(_username))
            _username = Preferences.Get("username", string.Empty);

        _role = currentUser?.Role ??
            Preferences.Get("current_role", "Patient");

        UserInfoLabel.Text = string.IsNullOrWhiteSpace(_username)
            ? "Verifikasi wajah pengguna"
            : $"Verifikasi wajah untuk {_username} ({_role})";

        StatusLabel.Text =
            "Status: Ambil foto untuk dibandingkan dengan template wajah di database.";
        VerifyButton.IsEnabled = false;
    }

    private async void OnCaptureVerifyClicked(object sender, EventArgs e)
    {
        await CaptureVerificationPhotoAsync();
    }

    private async Task CaptureVerificationPhotoAsync()
    {
        try
        {
            FileResult? photo;

            if (MediaPicker.Default.IsCaptureSupported)
            {
                photo = await MediaPicker.Default.CapturePhotoAsync();
            }
            else
            {
                await DisplayAlert(
                    "Kamera Tidak Tersedia",
                    "Kamera tidak tersedia. Pilih foto wajah yang jelas, menghadap depan, dan hanya berisi satu orang.",
                    "OK");

                photo = await MediaPicker.Default.PickPhotoAsync();
            }

            await SaveAndValidateVerificationPhotoAsync(photo);
        }
        catch
        {
            await PickPhotoAsFallbackAsync();
        }
    }

    private async Task PickPhotoAsFallbackAsync()
    {
        try
        {
            FileResult? photo = await MediaPicker.Default.PickPhotoAsync();
            await SaveAndValidateVerificationPhotoAsync(photo);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Gagal Mengambil Foto",
                $"Foto verifikasi belum berhasil diambil.\n\nDetail: {ex.Message}",
                "OK");

            ResetVerificationPhoto();
        }
    }

    private async Task SaveAndValidateVerificationPhotoAsync(FileResult? photo)
    {
        if (photo == null)
        {
            StatusLabel.Text = "Status: Pengambilan foto verifikasi dibatalkan.";
            VerifyButton.IsEnabled = false;
            return;
        }

        if (string.IsNullOrWhiteSpace(_username))
        {
            await DisplayAlert(
                "Data Login Tidak Ditemukan",
                "Username belum terbaca. Silakan login ulang.",
                "OK");
            return;
        }

        CaptureVerifyButton.IsEnabled = false;
        VerifyButton.IsEnabled = false;
        StatusLabel.Text = "Status: Mendeteksi wajah pada foto verifikasi...";

        try
        {
            await using Stream sourceStream = await photo.OpenReadAsync();

            string savedPath = await AppDatabase.SaveFacePhotoAsync(
                sourceStream,
                _username,
                "verification");

            FacePhotoAnalysisResult analysis =
                await FaceRecognitionService.AnalyzeAndCreateTemplateAsync(savedPath);

            if (!analysis.Success)
            {
                DeleteFileSafely(savedPath);
                ResetVerificationPhoto();

                await DisplayAlert(
                    "Foto Verifikasi Ditolak",
                    analysis.Message,
                    "Ambil Ulang");
                return;
            }

            DeleteFileSafely(_verificationPhotoPath);
            _verificationPhotoPath = savedPath;

            CapturedVerifyImage.Source = ImageSource.FromFile(_verificationPhotoPath);
            CapturedVerifyImage.IsVisible = true;
            VerifyPlaceholderLayout.IsVisible = false;

            StatusLabel.Text =
                "Status: Satu wajah terdeteksi. Klik verifikasi untuk membandingkan fitur wajah.";
            VerifyButton.IsEnabled = true;
        }
        finally
        {
            CaptureVerifyButton.IsEnabled = true;
        }
    }

    private async void OnVerifyFaceClicked(object sender, EventArgs e)
    {
        await VerifyFaceAndOpenDashboardAsync();
    }

    private async Task VerifyFaceAndOpenDashboardAsync()
    {
        if (string.IsNullOrWhiteSpace(_verificationPhotoPath) ||
            !File.Exists(_verificationPhotoPath))
        {
            await DisplayAlert(
                "Foto Verifikasi Belum Ada",
                "Ambil foto verifikasi terlebih dahulu.",
                "OK");
            return;
        }

        User? user = AuthService.GetCurrentUser() ??
            AuthService.GetUserByUsername(_username);

        if (user == null || user.Id <= 0)
        {
            await DisplayAlert(
                "Data Login Tidak Ditemukan",
                "User aktif tidak ditemukan. Silakan login ulang.",
                "OK");

            AuthService.Logout();
            await Navigation.PopToRootAsync();
            return;
        }

        if (!user.IsFaceRegistered ||
            string.IsNullOrWhiteSpace(user.FacePhotoPath) ||
            !File.Exists(user.FacePhotoPath))
        {
            await DisplayAlert(
                "Wajah Belum Terdaftar",
                "Foto wajah terdaftar tidak ditemukan. Silakan lakukan registrasi wajah ulang.",
                "OK");
            return;
        }

        VerifyButton.IsEnabled = false;
        CaptureVerifyButton.IsEnabled = false;
        StatusLabel.Text = "Status: Membandingkan template biometrik wajah...";

        try
        {
            FaceTemplate? storedTemplate =
                AppDatabase.GetFaceTemplateByUserId(user.Id);

            if (storedTemplate == null ||
                string.IsNullOrWhiteSpace(storedTemplate.DescriptorBase64))
            {
                FacePhotoAnalysisResult legacyTemplate =
                    await FaceRecognitionService.AnalyzeAndCreateTemplateAsync(
                        user.FacePhotoPath);

                if (!legacyTemplate.Success)
                {
                    await DisplayAlert(
                        "Template Wajah Tidak Valid",
                        $"Foto wajah lama tidak dapat dijadikan template. {legacyTemplate.Message} Silakan daftar ulang wajah.",
                        "OK");
                    return;
                }

                storedTemplate = new FaceTemplate
                {
                    UserId = user.Id,
                    Username = user.Username,
                    Algorithm = "LBPH-Grid-8x8-v1",
                    DescriptorBase64 = legacyTemplate.TemplateBase64,
                    DescriptorLength = legacyTemplate.DescriptorLength,
                    SourcePhotoPath = user.FacePhotoPath,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };

                AppDatabase.UpsertFaceTemplate(storedTemplate);
            }

            FaceRecognitionResult comparison =
                await FaceRecognitionService.ComparePhotoToTemplateAsync(
                    _verificationPhotoPath,
                    storedTemplate.DescriptorBase64);

            AppDatabase.AddFaceVerificationRecord(new FaceVerificationRecord
            {
                Username = user.Username,
                RegisteredFacePath = user.FacePhotoPath,
                VerificationPhotoPath = _verificationPhotoPath,
                Result = comparison.IsMatch ? "Matched" : "Rejected",
                SimilarityScore = comparison.SimilarityScore,
                RequiredScore = comparison.RequiredScore,
                IsMatch = comparison.IsMatch,
                Details = comparison.Message,
                VerifiedAt = DateTime.Now
            });

            if (!comparison.Success)
            {
                Preferences.Set("face_verified", false);
                StatusLabel.Text = "Status: Verifikasi gagal.";

                await DisplayAlert(
                    "Verifikasi Gagal",
                    comparison.Message,
                    "Ambil Ulang");
                return;
            }

            if (!comparison.IsMatch)
            {
                Preferences.Set("face_verified", false);
                StatusLabel.Text =
                    $"Status: Wajah tidak cocok. Skor {comparison.SimilarityScore:F2}, minimal {comparison.RequiredScore:F2}.";

                await DisplayAlert(
                    "Wajah Tidak Cocok",
                    $"Akses ditolak.\n\nSkor kemiripan: {comparison.SimilarityScore:F2}\nSkor minimal: {comparison.RequiredScore:F2}\n\nAmbil foto ulang dengan wajah menghadap depan dan pencahayaan yang sama.",
                    "OK");
                return;
            }

            Preferences.Set("face_verified", true);
            Preferences.Set(
                $"last_verify_photo_{user.Username}",
                _verificationPhotoPath);

            StatusLabel.Text =
                $"Status: Wajah cocok dengan skor {comparison.SimilarityScore:F2}.";

            await DisplayAlert(
                "Verifikasi Berhasil",
                $"Wajah cocok dengan data biometrik yang terdaftar.\n\nSkor kemiripan: {comparison.SimilarityScore:F2}\nSkor minimal: {comparison.RequiredScore:F2}",
                "Masuk Dashboard");

            await OpenDashboardByRoleAsync();
        }
        catch (Exception ex)
        {
            Preferences.Set("face_verified", false);
            StatusLabel.Text = "Status: Terjadi kesalahan saat verifikasi.";

            await DisplayAlert(
                "Verifikasi Gagal",
                $"Proses verifikasi wajah gagal.\n\nDetail: {ex.Message}",
                "OK");
        }
        finally
        {
            VerifyButton.IsEnabled = true;
            CaptureVerifyButton.IsEnabled = true;
        }
    }

    private async Task OpenDashboardByRoleAsync()
    {
        if (_role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            bool openedAdmin = await TryOpenPageAsync("AdminDashboardPage");

            if (openedAdmin)
                return;
        }

        if (_role.Equals("Health Worker", StringComparison.OrdinalIgnoreCase) ||
            _role.Equals("HealthWorker", StringComparison.OrdinalIgnoreCase) ||
            _role.Equals("Doctor", StringComparison.OrdinalIgnoreCase) ||
            _role.Equals("Tenaga Medis", StringComparison.OrdinalIgnoreCase))
        {
            bool openedHealthWorker = await TryOpenPageAsync(
                "HealthWorkerDashboardPage",
                "DoctorDashboardPage");

            if (openedHealthWorker)
                return;
        }

        bool openedPatient = await TryOpenPageAsync("PatientDashboardPage");

        if (openedPatient)
            return;

        await DisplayAlert(
            "Navigasi Gagal",
            "Dashboard tidak ditemukan. Cek nama file dashboard kamu.",
            "OK");
    }

    private async Task<bool> TryOpenPageAsync(params string[] possiblePageNames)
    {
        foreach (string pageName in possiblePageNames)
        {
            Type? pageType = typeof(App).Assembly
                .GetTypes()
                .FirstOrDefault(type =>
                    type.Name == pageName &&
                    typeof(Page).IsAssignableFrom(type));

            if (pageType == null)
                continue;

            object? pageObject = null;

            try
            {
                pageObject = Handler?.MauiContext?.Services.GetService(pageType);
            }
            catch
            {
                pageObject = null;
            }

            if (pageObject == null)
            {
                try
                {
                    pageObject = Activator.CreateInstance(pageType);
                }
                catch
                {
                    pageObject = null;
                }
            }

            if (pageObject is Page page)
            {
                await Navigation.PushAsync(page);
                return true;
            }
        }

        return false;
    }

    private void ResetVerificationPhoto()
    {
        _verificationPhotoPath = null;
        CapturedVerifyImage.Source = null;
        CapturedVerifyImage.IsVisible = false;
        VerifyPlaceholderLayout.IsVisible = true;
        StatusLabel.Text = "Status: Foto verifikasi belum valid.";
        VerifyButton.IsEnabled = false;
    }

    private static void DeleteFileSafely(string? filePath)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
                File.Delete(filePath);
        }
        catch
        {
            // File lama boleh tetap tersimpan bila sedang dipakai sistem.
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnRecognizeClicked(object sender, EventArgs e)
    {
        await CaptureVerificationPhotoAsync();
    }

    private async void OnVerifyClicked(object sender, EventArgs e)
    {
        await VerifyFaceAndOpenDashboardAsync();
    }

    private async void OnCaptureClicked(object sender, EventArgs e)
    {
        await CaptureVerificationPhotoAsync();
    }
}
