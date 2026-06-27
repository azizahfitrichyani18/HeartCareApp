using System.Diagnostics;
using HeartCareApp.Models;
using Microsoft.Maui.Storage;
using SQLite;

namespace HeartCareApp.Services;

public static class AppDatabase
{
    private static readonly object SyncRoot = new();
    private static SQLiteConnection? _database;

    public static string DatabasePath =>
        Path.Combine(FileSystem.AppDataDirectory, "heartcare_history.db3");

    public static string FaceFolderPath =>
        Path.Combine(FileSystem.AppDataDirectory, "Faces");

    public static SQLiteConnection Connection
    {
        get
        {
            lock (SyncRoot)
            {
                if (_database != null)
                    return _database;

                Directory.CreateDirectory(FileSystem.AppDataDirectory);
                Directory.CreateDirectory(FaceFolderPath);

                _database = new SQLiteConnection(
                    DatabasePath,
                    SQLiteOpenFlags.ReadWrite |
                    SQLiteOpenFlags.Create |
                    SQLiteOpenFlags.FullMutex);

                _database.CreateTable<User>();
                _database.CreateTable<MonitoringHistoryItem>();
                _database.CreateTable<FaceVerificationRecord>();
                _database.CreateTable<FaceTemplate>();

                EnsureMonitoringHistorySchema(_database);
                EnsureFaceVerificationSchema(_database);
                MigrateLegacyMonitoringRows(_database);

                Debug.WriteLine($"HEARTCARE DATABASE: {DatabasePath}");
                Debug.WriteLine($"HEARTCARE FACE FOLDER: {FaceFolderPath}");

                return _database;
            }
        }
    }

    public static void Initialize()
    {
        _ = Connection;
    }

    private static void EnsureMonitoringHistorySchema(SQLiteConnection database)
    {
        List<SQLiteConnection.ColumnInfo> columns =
            database.GetTableInfo("MonitoringHistoryItem");

        bool hasUserId = columns.Any(column =>
            string.Equals(column.Name, "UserId", StringComparison.OrdinalIgnoreCase));

        if (!hasUserId)
        {
            database.Execute(
                "ALTER TABLE [MonitoringHistoryItem] " +
                "ADD COLUMN [UserId] INTEGER NOT NULL DEFAULT 0");
        }

        database.Execute(
            "CREATE INDEX IF NOT EXISTS [IX_MonitoringHistory_UserId] " +
            "ON [MonitoringHistoryItem]([UserId])");
    }

    private static void EnsureFaceVerificationSchema(SQLiteConnection database)
    {
        List<SQLiteConnection.ColumnInfo> columns =
            database.GetTableInfo("FaceVerificationRecords");

        AddColumnIfMissing(
            database,
            columns,
            "SimilarityScore",
            "REAL NOT NULL DEFAULT 0");

        AddColumnIfMissing(
            database,
            columns,
            "RequiredScore",
            "REAL NOT NULL DEFAULT 0");

        AddColumnIfMissing(
            database,
            columns,
            "IsMatch",
            "INTEGER NOT NULL DEFAULT 0");

        AddColumnIfMissing(
            database,
            columns,
            "Details",
            "TEXT NOT NULL DEFAULT ''");

        database.Execute(
            "CREATE INDEX IF NOT EXISTS [IX_FaceVerification_Username] " +
            "ON [FaceVerificationRecords]([Username])");
    }

    private static void AddColumnIfMissing(
        SQLiteConnection database,
        List<SQLiteConnection.ColumnInfo> existingColumns,
        string columnName,
        string columnDefinition)
    {
        bool exists = existingColumns.Any(column =>
            string.Equals(
                column.Name,
                columnName,
                StringComparison.OrdinalIgnoreCase));

        if (exists)
            return;

        database.Execute(
            $"ALTER TABLE [FaceVerificationRecords] " +
            $"ADD COLUMN [{columnName}] {columnDefinition}");
    }

    private static void MigrateLegacyMonitoringRows(SQLiteConnection database)
    {
        database.Execute(
            "UPDATE [MonitoringHistoryItem] " +
            "SET [UserId] = COALESCE((" +
            "SELECT [Id] FROM [Users] " +
            "WHERE lower(trim([Users].[Username])) = " +
            "lower(trim([MonitoringHistoryItem].[Username])) " +
            "LIMIT 1), 0) " +
            "WHERE [UserId] = 0 " +
            "AND trim([Username]) <> ''");
    }

    public static async Task<string> SaveFacePhotoAsync(
        Stream sourceStream,
        string username,
        string photoType)
    {
        Initialize();

        string safeUsername = MakeSafeFileName(username);
        string safePhotoType = MakeSafeFileName(photoType);
        string fileName =
            $"{safeUsername}_{safePhotoType}_{DateTime.Now:yyyyMMdd_HHmmssfff}.jpg";
        string destinationPath = Path.Combine(FaceFolderPath, fileName);

        await using FileStream destinationStream = new(
            destinationPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None);

        await sourceStream.CopyToAsync(destinationStream);
        await destinationStream.FlushAsync();

        return destinationPath;
    }

    public static FaceTemplate? GetFaceTemplateByUserId(int userId)
    {
        if (userId <= 0)
            return null;

        return Connection
            .Table<FaceTemplate>()
            .FirstOrDefault(template => template.UserId == userId);
    }

    public static void UpsertFaceTemplate(FaceTemplate template)
    {
        if (template == null)
            throw new ArgumentNullException(nameof(template));

        if (template.UserId <= 0)
            throw new ArgumentException("UserId template wajah tidak valid.");

        FaceTemplate? existing = GetFaceTemplateByUserId(template.UserId);

        if (existing == null)
        {
            template.Id = 0;
            template.CreatedAt = template.CreatedAt == default
                ? DateTime.Now
                : template.CreatedAt;
            template.UpdatedAt = DateTime.Now;
            Connection.Insert(template);
            return;
        }

        template.Id = existing.Id;
        template.CreatedAt = existing.CreatedAt;
        template.UpdatedAt = DateTime.Now;
        Connection.Update(template);
    }

    public static void AddFaceVerificationRecord(FaceVerificationRecord record)
    {
        if (record == null)
            throw new ArgumentNullException(nameof(record));

        if (record.VerifiedAt == default)
            record.VerifiedAt = DateTime.Now;

        Connection.Insert(record);
    }

    private static string MakeSafeFileName(string value)
    {
        string result = string.IsNullOrWhiteSpace(value)
            ? "unknown"
            : value.Trim();

        foreach (char invalidChar in Path.GetInvalidFileNameChars())
            result = result.Replace(invalidChar, '_');

        return result.Replace(' ', '_');
    }
}
