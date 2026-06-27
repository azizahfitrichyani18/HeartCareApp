HEARTCARE BUILD FIX

Masalah versi sebelumnya:
- Project dijalankan dengan Any CPU.
- OpenCvSharp memakai native Windows DLL dan harus memakai arsitektur x64.
- MSIX menambah proses deployment yang tidak diperlukan untuk demo Visual Studio.

Perbaikan:
- Platform dipaksa x64.
- RuntimeIdentifier dipaksa win-x64.
- WindowsPackageType diubah menjadi None agar Run lebih stabil.
- Solution hanya menyediakan konfigurasi x64.

LANGKAH:
1. Ekstrak ZIP ke folder baru.
2. Tutup semua Visual Studio lama.
3. Jalankan RESET_BUILD.cmd satu kali.
4. Setelah build berhasil, buka HeartCareApp.sln.
5. Pastikan toolbar menunjukkan x64 dan Windows Machine.
6. Tekan Run.
