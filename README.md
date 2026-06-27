# HeartCareApp

HeartCare adalah prototype aplikasi monitoring BPM berbasis .NET MAUI dengan tiga role pengguna, yaitu Patient, Admin, dan Health Worker.

## Fitur Utama

* Login dan registrasi pengguna
* Registrasi dan verifikasi wajah
* Dashboard berdasarkan role
* Simulasi monitoring BPM
* Klasifikasi Rule-Based
* Fuzzy Logic
* Neural Network sederhana
* Penyimpanan riwayat menggunakan SQLite
* HeartCare AI menggunakan Gemini API
* Local fallback ketika API tidak merespons

## Konfigurasi Gemini API

API key tidak disertakan dalam repository untuk menjaga keamanan.

1. Buka folder `Services`
2. Salin isi file `AppSecrets.example.txt`
3. Buat file baru bernama `AppSecrets.cs`
4. Masukkan API key Gemini pribadi pada bagian berikut:

```csharp
internal const string GeminiApiKey = "API_KEY_KAMU";
```

File `AppSecrets.cs` sudah dimasukkan ke `.gitignore` sehingga tidak akan terunggah ke GitHub.

## Teknologi

* C#
* .NET MAUI
* SQLite
* Fuzzy Logic
* Neural Network
* Gemini API

## Catatan

Data BPM pada prototype masih berupa simulasi. Aplikasi ini dibuat untuk kebutuhan pengembangan perangkat lunak dan bukan sebagai alat diagnosis medis.
