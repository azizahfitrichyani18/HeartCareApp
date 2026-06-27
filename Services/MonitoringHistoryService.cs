using System.Runtime.CompilerServices;
using HeartCareApp.Models;
using Microsoft.Maui.Storage;
using SQLite;

namespace HeartCareApp.Services;

public class MonitoringHistoryService
{
    private static SQLiteAsyncConnection? _database;
    private static readonly SemaphoreSlim InitLock = new(1, 1);

    private static async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        if (_database != null)
            return _database;

        await InitLock.WaitAsync();

        try
        {
            if (_database == null)
            {
                AppDatabase.Initialize();
                _database = new SQLiteAsyncConnection(AppDatabase.DatabasePath);
                await _database.CreateTableAsync<MonitoringHistoryItem>();
            }
        }
        finally
        {
            InitLock.Release();
        }

        return _database;
    }

    public async Task AddHistoryAsync(MonitoringHistoryItem item)
    {
        User? currentUser = AuthService.GetCurrentUser();

        if (currentUser == null || currentUser.Id <= 0)
            throw new InvalidOperationException("Sesi pengguna tidak ditemukan. Silakan login ulang.");

        item.UserId = currentUser.Id;
        item.Username = currentUser.Username;

        if (item.RecordedAt == default)
            item.RecordedAt = DateTime.Now;

        SQLiteAsyncConnection database = await GetDatabaseAsync();
        await database.InsertAsync(item);

        SaveLatestPreferences(item);
    }

    public Task Add(MonitoringHistoryItem item) => AddHistoryAsync(item);

    public async Task<List<MonitoringHistoryItem>> GetAllAsync()
    {
        SQLiteAsyncConnection database = await GetDatabaseAsync();

        return await database.Table<MonitoringHistoryItem>()
            .OrderByDescending(item => item.RecordedAt)
            .ToListAsync();
    }

    public async Task<List<MonitoringHistoryItem>> GetByUserIdAsync(int userId)
    {
        if (userId <= 0)
            return new List<MonitoringHistoryItem>();

        SQLiteAsyncConnection database = await GetDatabaseAsync();

        return await database.Table<MonitoringHistoryItem>()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.RecordedAt)
            .ToListAsync();
    }

    public async Task<List<MonitoringHistoryItem>> GetByUsernameAsync(string username)
    {
        User? user = AuthService.GetUserByUsername(username);
        return user == null
            ? new List<MonitoringHistoryItem>()
            : await GetByUserIdAsync(user.Id);
    }

    public async Task<List<MonitoringHistoryItem>> GetLatestHistoryAsync(
        int userId,
        int limit = 5)
    {
        if (userId <= 0)
            return new List<MonitoringHistoryItem>();

        SQLiteAsyncConnection database = await GetDatabaseAsync();

        return await database.Table<MonitoringHistoryItem>()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.RecordedAt)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<MonitoringHistoryItem?> GetLatestItemAsync(int userId)
    {
        if (userId <= 0)
            return null;

        SQLiteAsyncConnection database = await GetDatabaseAsync();

        return await database.Table<MonitoringHistoryItem>()
            .Where(item => item.UserId == userId)
            .OrderByDescending(item => item.RecordedAt)
            .FirstOrDefaultAsync();
    }

    public async Task DeleteAllHistoryAsync(int userId = 0)
    {
        SQLiteAsyncConnection database = await GetDatabaseAsync();

        List<MonitoringHistoryItem> items = userId > 0
            ? await database.Table<MonitoringHistoryItem>()
                .Where(item => item.UserId == userId)
                .ToListAsync()
            : await database.Table<MonitoringHistoryItem>().ToListAsync();

        foreach (MonitoringHistoryItem item in items)
            await database.DeleteAsync(item);
    }

    public static HistoryList GetAll()
    {
        try
        {
            SQLiteAsyncConnection database = GetDatabaseAsync().GetAwaiter().GetResult();
            List<MonitoringHistoryItem> data = database
                .Table<MonitoringHistoryItem>()
                .OrderByDescending(item => item.RecordedAt)
                .ToListAsync()
                .GetAwaiter()
                .GetResult();

            return new HistoryList(data);
        }
        catch
        {
            return new HistoryList(new List<MonitoringHistoryItem>());
        }
    }

    public static HistoryList GetAll(string username)
    {
        try
        {
            User? user = AuthService.GetUserByUsername(username);

            if (user == null)
                return new HistoryList(new List<MonitoringHistoryItem>());

            SQLiteAsyncConnection database = GetDatabaseAsync().GetAwaiter().GetResult();
            List<MonitoringHistoryItem> data = database
                .Table<MonitoringHistoryItem>()
                .Where(item => item.UserId == user.Id)
                .OrderByDescending(item => item.RecordedAt)
                .ToListAsync()
                .GetAwaiter()
                .GetResult();

            return new HistoryList(data);
        }
        catch
        {
            return new HistoryList(new List<MonitoringHistoryItem>());
        }
    }

    private static void SaveLatestPreferences(MonitoringHistoryItem item)
    {
        string suffix = $"user_{item.UserId}";
        string time = item.RecordedAt.ToString("dd MMM yyyy, HH:mm");

        Preferences.Set($"latest_bpm_{suffix}", item.Bpm.ToString());
        Preferences.Set($"latest_rule_based_{suffix}", item.RuleStatus);
        Preferences.Set($"latest_fuzzy_{suffix}", item.ConditionLevel);
        Preferences.Set($"latest_ann_{suffix}", item.AnnStatus);
        Preferences.Set($"latest_monitoring_time_{suffix}", time);
    }
}

public class HistoryList : List<MonitoringHistoryItem>
{
    public HistoryList(List<MonitoringHistoryItem> items) : base(items)
    {
    }

    public TaskAwaiter<List<MonitoringHistoryItem>> GetAwaiter()
    {
        return Task.FromResult<List<MonitoringHistoryItem>>(this).GetAwaiter();
    }
}
