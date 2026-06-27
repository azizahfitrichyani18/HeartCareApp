using System.Text.Json;
using HeartCareApp.Models;
using Microsoft.Maui.Storage;
using SQLite;

namespace HeartCareApp.Services;

public static class AuthService
{
    private const string LegacyUsersKey = "heartcare_users";
    private const string CurrentUsernameKey = "current_username";
    private const string CurrentUserIdKey = "current_user_id";
    private const string CurrentRoleKey = "current_role";

    public static User? CurrentUser { get; private set; }
    public static User? PendingRegistration { get; set; }

    static AuthService()
    {
        AppDatabase.Initialize();
        MigrateLegacyUsersFromPreferences();
        LoadCurrentUser();
    }

    public static AuthResult Register(User user)
    {
        if (user == null)
        {
            return new AuthResult
            {
                Success = false,
                Message = "Data user tidak valid."
            };
        }

        if (string.IsNullOrWhiteSpace(user.Username) ||
            string.IsNullOrWhiteSpace(user.Password) ||
            string.IsNullOrWhiteSpace(user.Role))
        {
            return new AuthResult
            {
                Success = false,
                Message = "Username, password, dan role wajib diisi."
            };
        }

        string normalizedUsername = user.Username.Trim();

        bool usernameExists = GetUsers().Any(existingUser =>
            string.Equals(
                existingUser.Username?.Trim(),
                normalizedUsername,
                StringComparison.OrdinalIgnoreCase));

        if (usernameExists)
        {
            return new AuthResult
            {
                Success = false,
                Message = "Username sudah terdaftar."
            };
        }

        user.Id = 0;
        user.Username = normalizedUsername;
        user.Password = user.Password.Trim();
        user.Role = NormalizeRole(user.Role);
        user.Status = string.IsNullOrWhiteSpace(user.Status)
            ? "Active"
            : user.Status;
        user.CreatedAt = user.CreatedAt == default
            ? DateTime.Now
            : user.CreatedAt;

        try
        {
            AppDatabase.Connection.Insert(user);
            PendingRegistration = null;

            return new AuthResult
            {
                Success = true,
                Message = "Registrasi berhasil.",
                User = user
            };
        }
        catch (SQLiteException ex)
        {
            return new AuthResult
            {
                Success = false,
                Message = $"Registrasi gagal disimpan ke database: {ex.Message}"
            };
        }
    }

    public static AuthResult Login(string username, string password, string role)
    {
        if (string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(role))
        {
            return new AuthResult
            {
                Success = false,
                Message = "Username, password, dan role wajib diisi."
            };
        }

        string inputUsername = username.Trim();
        string inputPassword = password.Trim();
        string inputRole = NormalizeRole(role);

        User? user = GetUsers().FirstOrDefault(existingUser =>
            string.Equals(
                existingUser.Username?.Trim(),
                inputUsername,
                StringComparison.OrdinalIgnoreCase) &&
            string.Equals(
                existingUser.Password?.Trim(),
                inputPassword,
                StringComparison.Ordinal) &&
            string.Equals(
                NormalizeRole(existingUser.Role),
                inputRole,
                StringComparison.OrdinalIgnoreCase));

        if (user == null)
        {
            return new AuthResult
            {
                Success = false,
                Message = "USERNAME, PASSWORD, ATAU ROLE TIDAK COCOK."
            };
        }

        user.Role = NormalizeRole(user.Role);
        SetCurrentUser(user);

        return new AuthResult
        {
            Success = true,
            Message = "Login berhasil.",
            User = user
        };
    }

    public static void Logout()
    {
        CurrentUser = null;

        Preferences.Remove(CurrentUserIdKey);
        Preferences.Remove(CurrentUsernameKey);
        Preferences.Remove("logged_in_username");
        Preferences.Remove("username");
        Preferences.Remove(CurrentRoleKey);
        Preferences.Remove("face_verified");
    }

    public static User? GetCurrentUser()
    {
        if (CurrentUser != null && CurrentUser.Id > 0)
            return CurrentUser;

        int storedUserId = Preferences.Get(CurrentUserIdKey, 0);

        if (storedUserId > 0)
        {
            CurrentUser = GetUserById(storedUserId);

            if (CurrentUser != null)
                return CurrentUser;
        }

        string storedUsername = Preferences.Get(CurrentUsernameKey, string.Empty);

        if (string.IsNullOrWhiteSpace(storedUsername))
            storedUsername = Preferences.Get("logged_in_username", string.Empty);

        if (string.IsNullOrWhiteSpace(storedUsername))
            storedUsername = Preferences.Get("username", string.Empty);

        if (string.IsNullOrWhiteSpace(storedUsername))
            return null;

        CurrentUser = GetUserByUsername(storedUsername);

        if (CurrentUser != null)
            SetCurrentUser(CurrentUser);

        return CurrentUser;
    }

    public static int GetCurrentUserId()
    {
        return GetCurrentUser()?.Id ?? 0;
    }

    public static List<User> GetUsers()
    {
        try
        {
            List<User> users = AppDatabase.Connection
                .Table<User>()
                .OrderBy(user => user.Id)
                .ToList();

            foreach (User user in users)
                user.Role = NormalizeRole(user.Role);

            return users;
        }
        catch
        {
            return new List<User>();
        }
    }

    public static User? GetUserById(int userId)
    {
        if (userId <= 0)
            return null;

        try
        {
            User? user = AppDatabase.Connection
                .Table<User>()
                .FirstOrDefault(item => item.Id == userId);

            if (user != null)
                user.Role = NormalizeRole(user.Role);

            return user;
        }
        catch
        {
            return null;
        }
    }

    public static User? GetUserByUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;

        return GetUsers().FirstOrDefault(user =>
            string.Equals(
                user.Username?.Trim(),
                username.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }

    public static void UpdateUser(User updatedUser)
    {
        if (updatedUser == null || string.IsNullOrWhiteSpace(updatedUser.Username))
            return;

        User? storedUser = updatedUser.Id > 0
            ? GetUserById(updatedUser.Id)
            : GetUserByUsername(updatedUser.Username);

        if (storedUser == null)
            return;

        updatedUser.Id = storedUser.Id;
        updatedUser.Role = NormalizeRole(updatedUser.Role);
        AppDatabase.Connection.Update(updatedUser);

        if (GetCurrentUserId() == updatedUser.Id)
            SetCurrentUser(updatedUser);
    }

    public static void DeleteUser(string username)
    {
        User? user = GetUserByUsername(username);

        if (user == null)
            return;

        AppDatabase.Connection.Delete(user);

        if (GetCurrentUserId() == user.Id)
            Logout();
    }

    public static void SaveUsers(List<User> users)
    {
        if (users == null)
            return;

        SQLiteConnection database = AppDatabase.Connection;

        database.RunInTransaction(() =>
        {
            database.DeleteAll<User>();

            foreach (User user in users)
            {
                user.Id = 0;
                user.Username = user.Username?.Trim() ?? string.Empty;
                user.Password = user.Password?.Trim() ?? string.Empty;
                user.Role = NormalizeRole(user.Role);
                user.Status = string.IsNullOrWhiteSpace(user.Status)
                    ? "Active"
                    : user.Status;
                user.CreatedAt = user.CreatedAt == default
                    ? DateTime.Now
                    : user.CreatedAt;

                database.Insert(user);
            }
        });
    }

    private static void SetCurrentUser(User user)
    {
        CurrentUser = user;

        Preferences.Set(CurrentUserIdKey, user.Id);
        Preferences.Set(CurrentUsernameKey, user.Username);
        Preferences.Set("logged_in_username", user.Username);
        Preferences.Set("username", user.Username);
        Preferences.Set(CurrentRoleKey, NormalizeRole(user.Role));
    }

    private static void LoadCurrentUser()
    {
        CurrentUser = null;
        _ = GetCurrentUser();
    }

    private static void MigrateLegacyUsersFromPreferences()
    {
        try
        {
            if (AppDatabase.Connection.Table<User>().Count() > 0)
                return;

            string json = Preferences.Get(LegacyUsersKey, string.Empty);

            if (string.IsNullOrWhiteSpace(json))
                return;

            List<User>? legacyUsers = JsonSerializer.Deserialize<List<User>>(json);

            if (legacyUsers == null || legacyUsers.Count == 0)
                return;

            foreach (User user in legacyUsers)
            {
                user.Id = 0;
                user.Username = user.Username?.Trim() ?? string.Empty;
                user.Password = user.Password?.Trim() ?? string.Empty;
                user.Role = NormalizeRole(user.Role);
                user.Status = string.IsNullOrWhiteSpace(user.Status)
                    ? "Active"
                    : user.Status;
                user.CreatedAt = user.CreatedAt == default
                    ? DateTime.Now
                    : user.CreatedAt;

                if (string.IsNullOrWhiteSpace(user.FacePhotoPath))
                {
                    user.FacePhotoPath = Preferences.Get(
                        $"face_photo_{user.Username}",
                        string.Empty);
                }

                if (!string.IsNullOrWhiteSpace(user.FacePhotoPath))
                    user.IsFaceRegistered = true;

                if (!string.IsNullOrWhiteSpace(user.Username))
                    AppDatabase.Connection.Insert(user);
            }
        }
        catch
        {
            // Data lama tetap dibiarkan di Preferences jika migrasi gagal.
        }
    }

    public static string NormalizeRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
            return string.Empty;

        string cleanedRole = role.Trim().ToLowerInvariant();

        return cleanedRole switch
        {
            "patient" => "Patient",
            "pasien" => "Patient",

            "admin" => "Admin",
            "administrator" => "Admin",
            "admin dashboard" => "Admin",

            "health worker" => "Health Worker",
            "healthworker" => "Health Worker",
            "medical staff" => "Health Worker",
            "tenaga medis" => "Health Worker",
            "tenaga kesehatan" => "Health Worker",
            "dokter" => "Health Worker",
            "perawat" => "Health Worker",

            _ => role.Trim()
        };
    }
}
