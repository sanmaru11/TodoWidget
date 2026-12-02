using System.Text;
using System.Text.Json;

namespace TodoWidget.Core;

public class LoadResult
{
    public TodoData Data { get; set; } = null!;
    public bool RecoveredFromBackup { get; set; }
    public string BackupName { get; set; } = "";
}

public class TodoStore
{
    static readonly UTF8Encoding Utf8 = new(false);
    readonly string _folder;
    readonly IClock _clock;

    public TodoStore(string folder, IClock clock) { _folder = folder; _clock = clock; }

    public string DataPath => Path.Combine(_folder, "todo.json");
    string SettingsPath => Path.Combine(_folder, "settings.json");
    string BackupDir => Path.Combine(_folder, "backup");
    string DayStamp => _clock.Today.ToString("yyyyMMdd");

    public LoadResult Load()
    {
        if (!File.Exists(DataPath))
            return new LoadResult { Data = TodoData.CreateDefault() };
        try
        {
            return new LoadResult { Data = ReadData(DataPath) };
        }
        catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException)
        {
            return Recover();
        }
    }

    static TodoData ReadData(string path)
    {
        var data = TodoJson.Deserialize(File.ReadAllText(path, Utf8));
        if (data.Tabs == null || data.Tabs.Count == 0) // 탭은 최소 1개
            data.Tabs = TodoData.CreateDefault().Tabs;
        return data;
    }

    LoadResult Recover()
    {
        // 깨진 파일은 복구 전에 따로 보관
        try { File.Copy(DataPath, Path.Combine(_folder, $"todo.corrupt-{DayStamp}.json"), true); }
        catch (IOException) { }

        var backups = Directory.Exists(BackupDir)
            ? Directory.GetFiles(BackupDir, "todo-????????.json").OrderByDescending(p => p, StringComparer.Ordinal)
            : Enumerable.Empty<string>();
        foreach (var path in backups)
        {
            try
            {
                return new LoadResult { Data = ReadData(path), RecoveredFromBackup = true, BackupName = Path.GetFileName(path) };
            }
            catch (Exception e) when (e is JsonException || e is IOException) { } // 이 백업도 깨졌으면 더 오래된 것으로
        }
        return new LoadResult { Data = TodoData.CreateDefault() };
    }

    public void Save(TodoData d) => WriteAtomic(DataPath, TodoJson.Serialize(d));

    void WriteAtomic(string path, string content)
    {
        Directory.CreateDirectory(_folder);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, content, Utf8);
        if (File.Exists(path)) File.Replace(tmp, path, null);
        else File.Move(tmp, path);
    }

    public void BackupIfNeeded(int keep = 30)
    {
        if (!File.Exists(DataPath)) return;
        Directory.CreateDirectory(BackupDir);
        var today = Path.Combine(BackupDir, $"todo-{DayStamp}.json");
        if (!File.Exists(today)) File.Copy(DataPath, today);
        var all = Directory.GetFiles(BackupDir, "todo-????????.json").OrderBy(p => p, StringComparer.Ordinal).ToList();
        foreach (var old in all.Take(Math.Max(0, all.Count - keep))) File.Delete(old);
    }

    public AppSettings LoadSettings()
    {
        try
        {
            return File.Exists(SettingsPath)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath, Utf8)) ?? new AppSettings()
                : new AppSettings();
        }
        catch (Exception e) when (e is JsonException || e is IOException)
        {
            return new AppSettings(); // 설정이 깨져도 앱은 켜진다
        }
    }

    public void SaveSettings(AppSettings s) =>
        WriteAtomic(SettingsPath, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
}
