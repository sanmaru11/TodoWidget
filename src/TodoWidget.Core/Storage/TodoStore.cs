using System.Text;
using System.Text.Json;

namespace TodoWidget.Core;

public class LoadResult
{
    public TodoData Data { get; set; } = null!;
    public bool RecoveredFromBackup { get; set; }
    public string BackupName { get; set; } = "";
    /// <summary>파일이 이 프로그램보다 새 버전이 만든 것이다(모르는 내용은 저장 때 빠지므로 원본을 따로 보관했다).</summary>
    public bool NewerThanApp { get; set; }
}

public class TodoStore
{
    static readonly UTF8Encoding Utf8 = new(false);
    readonly string _folder;
    readonly IClock _clock;
    readonly IReadOnlyList<Action<TodoData>> _steps;

    public TodoStore(string folder, IClock clock, IReadOnlyList<Action<TodoData>>? steps = null)
    {
        _folder = folder;
        _clock = clock;
        _steps = steps ?? TodoMigrations.Steps;
    }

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
            var data = ReadData(DataPath);
            var result = new LoadResult { Data = data };
            var current = _steps.Count + 1;
            if (data.Version > current)
            {
                // 새 버전이 만든 파일: 원본을 지켜 두고(이 버전은 모르는 필드를 저장 때 버린다) 그대로 읽는다
                KeepCopy($"todo.from-v{data.Version}.json");
                result.NewerThanApp = true;
            }
            else if (data.Version < current)
            {
                // 옛 형식: 바꾸기 전 원본을 보관한 뒤 올려서 바로 저장한다
                KeepCopy($"todo.before-v{current}.json");
                TodoMigrations.Apply(data, _steps);
                Save(data);
            }
            return result;
        }
        catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException)
        {
            return Recover();
        }
    }

    void KeepCopy(string name)
    {
        var target = Path.Combine(_folder, name);
        if (!File.Exists(target)) File.Copy(DataPath, target); // 이미 있으면 처음 원본을 지키려고 덮어쓰지 않는다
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

    public void Save(TodoData d)
    {
        d.Version = _steps.Count + 1;
        WriteAtomic(DataPath, TodoJson.Serialize(d));
    }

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
