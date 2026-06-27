@echo off
setlocal
cd /d "%~dp0"

echo Menutup sisa output build lama...
if exist .vs rmdir /s /q .vs
if exist bin rmdir /s /q bin
if exist obj rmdir /s /q obj

echo Membersihkan cache NuGet...
dotnet nuget locals all --clear

echo Restore package untuk Windows x64...
dotnet restore HeartCareApp.csproj -r win-x64

if errorlevel 1 (
  echo.
  echo RESTORE GAGAL. Pastikan workload .NET MAUI dan .NET 9 terpasang.
  pause
  exit /b 1
)

echo Build Debug x64...
dotnet build HeartCareApp.csproj -c Debug -p:Platform=x64 -r win-x64

if errorlevel 1 (
  echo.
  echo BUILD MASIH GAGAL. Salin seluruh pesan merah dari jendela ini.
  pause
  exit /b 1
)

echo.
echo BUILD BERHASIL. Buka HeartCareApp.sln lalu Run Windows Machine.
pause
