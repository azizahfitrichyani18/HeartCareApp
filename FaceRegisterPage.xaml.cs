using HeartCareApp.Models;
using HeartCareApp.Services;

namespace HeartCareApp;

public partial class FaceRegisterPage : ContentPage
{
    private string? _capturedPhotoPath;
    private string? _capturedTemplateBase64;
    private int _descriptorLength;

    public FaceRegisterPage()
    {
        InitializeComponent();
        LoadPendingUserInfo();
    }

    private void LoadPendingUserInfo()
    {
        User? user = AuthService.PendingRegistration;

        if (user == null)
        {
            UserInfoLabel.Text = "Data registrasi belum ditemukan.";
            StatusLabel.Text = "Status: Silakan kembali ke halaman daftar.";
            FinishButton.IsEnabled = false;
            return;
        }

        UserInfoLabel.Text = $"Registrasi wajah untuk {user.Username} ({user.Role})";
        StatusLabel.Text = "Status: Belum ada foto wajah yang diambil.";
        FinishButton.IsEnabled = false;
    }

    private async void OnCaptureFaceClicked(object sender, EventArgs e)
    {
        await CaptureFacePhotoAsync();
    }

    private async Task CaptureFacePhotoAsync()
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

            await SaveAndAnalyzePhotoAsync(photo);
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
            await SaveAndAnalyzePhotoAsync(photo);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Gagal Mengambil Foto",
                $"Foto wajah belum berhasil diambil.\n\nDetail: {ex.Message}",
                "OK");

            ResetCapturedFace();
        }
    }

    private async Task SaveAndAnalyzePhotoAsync(FileResult? photo)
    {
        if (photo == null)
        {
            StatusLabel.Text = "Status: Pengambilan foto dibatalkan.";
            FinishButton.IsEnabled = false;
            return;
        }

        User? user = AuthService.PendingRegistration;

        if (user == null)
        {
            await DisplayAlert(
                "Data Tidak Ditemukan",
                "Data registrasi belum ditemukan. Silakan daftar ulang.",
                "OK");
            return;
        }

        FinishButton.IsEnabled = false;
        CaptureButton.IsEnabled = false;
        StatusLabel.Text = "Status: Mendeteksi wajah dan membuat template biometrik...";

        try
        {
            await using Stream sourceStream = await photo.OpenReadAsync();

            string savedPath = await AppDatabase.SaveFacePhotoAsync(
                sourceStream,
                user.Username,
                "registered");

            FacePhotoAnalysisResult analysis =
                await FaceRecognitionService.AnalyzeAndCreateTemplateAsync(savedPath);

            if (!analysis.Success)
            {
                DeleteFileSafely(savedPath);
                ResetCapturedFace();

                await DisplayAlert(
                    "Foto Wajah Ditolak",
                    analysis.Message,
                    "Ambil Ulang");
                return;
            }

            _capturedPhotoPath = savedPath;
            _capturedTemplateBase64 = analysis.TemplateBase64;
            _descriptorLength = analysis.DescriptorLength;

            CapturedFaceImage.Source = ImageSource.FromFile(_capturedPhotoPath);
            CapturedFaceImage.IsVisible = true;
            CameraPlaceholderLayout.IsVisible = false;

            StatusLabel.Text =
                "Status: Satu wajah terdeteksi. Template biometrik siap disimpan.";
            FinishButton.IsEnabled = true;
        }
        finally
        {
            CaptureButton.IsEnabled = true;
        }
    }

    private async void OnFinishRegisterClicked(object sender, EventArgs e)
    {
        await CompleteFaceRegistrationAsync();
    }

    private async Task CompleteFaceRegistrationAsync()
    {
        if (string.IsNullOrWhiteSpace(_capturedPhotoPath) ||
            !File.Exists(_capturedPhotoPath) ||
            string.IsNullOrWhiteSpace(_capturedTemplateBase64) ||
            _descriptorLength <= 0)
        {
            await DisplayAlert(
                "Template Wajah Belum Ada",
                "Ambil foto wajah yang valid terlebih dahulu.",
                "OK");
            return;
        }

        User? user = AuthService.PendingRegistration;

        if (user == null)
        {
            await DisplayAlert(
                "Data Tidak Ditemukan",
                "Data registrasi belum ditemukan. Silakan daftar ulang.",
                "OK");

            await Navigation.PopAsync();
            return;
        }

        FinishButton.IsEnabled = false;
        StatusLabel.Text = "Status: Menyimpan akun dan template biometrik ke database...";

        user.IsFaceRegistered = true;
        user.FacePhotoPath = _capturedPhotoPath;
        user.Status = "Aktif";

        AuthResult result = AuthService.Register(user);

        if (!result.Success)
        {
            FinishButton.IsEnabled = true;
            StatusLabel.Text = "Status: Registrasi gagal.";
            await DisplayAlert("Registrasi Gagal", result.Message, "OK");
            return;
        }

        User? registeredUser = result.User ??
            AuthService.GetUserByUsername(user.Username);

        if (registeredUser == null || registeredUser.Id <= 0)
        {
            AuthService.DeleteUser(user.Username);
            FinishButton.IsEnabled = true;

            await DisplayAlert(
                "Registrasi Gagal",
                "UserId tidak berhasil dibuat. Silakan ulangi registrasi.",
                "OK");
            return;
        }

        try
        {
            AppDatabase.UpsertFaceTemplate(new FaceTemplate
            {
                UserId = registeredUser.Id,
                Username = registeredUser.Username,
                Algorithm = "LBPH-Grid-8x8-v1",
                DescriptorBase64 = _capturedTemplateBase64,
                DescriptorLength = _descriptorLength,
                SourcePhotoPath = _capturedPhotoPath,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            AuthService.DeleteUser(registeredUser.Username);
            DeleteFileSafely(_capturedPhotoPath);
            ResetCapturedFace();

            await DisplayAlert(
                "Registrasi Gagal",
                $"Template biometrik gagal disimpan ke database.\n\nDetail: {ex.Message}",
                "OK");
            return;
        }

        Preferences.Set($"face_registered_{registeredUser.Id}", true);
        Preferences.Set(
            $"face_photo_{registeredUser.Username}",
            registeredUser.FacePhotoPath);
        Preferences.Remove("pending_username");
        Preferences.Remove("pending_role");

        AuthService.Logout();

        await DisplayAlert(
            "Registrasi Berhasil",
            "Akun, foto wajah, dan template biometrik berhasil disimpan. Silakan login kembali.",
            "OK");

        await Navigation.PopToRootAsync();
    }

    private void ResetCapturedFace()
    {
        _capturedPhotoPath = null;
        _capturedTemplateBase64 = null;
        _descriptorLength = 0;

        CapturedFaceImage.Source = null;
        CapturedFaceImage.IsVisible = false;
        CameraPlaceholderLayout.IsVisible = true;
        StatusLabel.Text = "Status: Foto wajah belum valid.";
        FinishButton.IsEnabled = false;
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
            // Penghapusan file tidak boleh menghentikan proses registrasi.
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
        await CaptureFacePhotoAsync();
    }

    private async void OnCaptureClicked(object sender, EventArgs e)
    {
        await CaptureFacePhotoAsync();
    }

    private async void OnTakePhotoClicked(object sender, EventArgs e)
    {
        await CaptureFacePhotoAsync();
    }

    private async void OnRegisterFaceClicked(object sender, EventArgs e)
    {
        await CaptureFacePhotoAsync();
    }

    private async void OnFinishClicked(object sender, EventArgs e)
    {
        await CompleteFaceRegistrationAsync();
    }
}
