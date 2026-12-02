namespace TodoWidget.Core.Tests;

public class TodoStoreTests : IDisposable
{
    static readonly DateOnly Today = new(2026, 12, 2);
    readonly string _dir = Path.Combine(Path.GetTempPath(), "todowidget-test-" + Guid.NewGuid().ToString("N"));

    TodoStore Store() => new(_dir, new FixedClock(Today));
    string BackupDir => Path.Combine(_dir, "backup");

    static TodoData DataWith(string itemText)
    {
        var d = TodoData.CreateDefault();
        d.Tabs[0].Items.Add(new Item { Id = "1", Text = itemText, AddedDate = new DateOnly(2026, 12, 1) });
        return d;
    }

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    [Fact] public void Load_Missing_ReturnsDefault()
    {
        var r = Store().Load();
        Assert.False(r.RecoveredFromBackup);
        Assert.Single(r.Data.Tabs);
    }

    [Fact] public void Save_ThenLoad_RoundTrips()
    {
        var s = Store();
        s.Save(DataWith("저장 확인"));
        var r = s.Load();
        Assert.False(r.RecoveredFromBackup);
        Assert.Equal("저장 확인", r.Data.Tabs[0].Items[0].Text);
    }

    [Fact] public void Save_IsAtomic_NoTempLeft()
    {
        var s = Store();
        s.Save(DataWith("a"));
        s.Save(DataWith("b")); // 덮어쓰기 경로(File.Replace)도 확인
        Assert.Empty(Directory.GetFiles(_dir, "*.tmp"));
        Assert.Equal("b", s.Load().Data.Tabs[0].Items[0].Text);
    }

    [Fact] public void Load_CorruptFile_FallsBackToLatestBackup()
    {
        var s = Store();
        Directory.CreateDirectory(BackupDir);
        File.WriteAllText(Path.Combine(BackupDir, "todo-20261130.json"), TodoJson.Serialize(DataWith("1130")));
        File.WriteAllText(Path.Combine(BackupDir, "todo-20261201.json"), TodoJson.Serialize(DataWith("1201")));
        File.WriteAllText(s.DataPath, "{broken");
        var r = s.Load();
        Assert.True(r.RecoveredFromBackup);
        Assert.Equal("todo-20261201.json", r.BackupName);
        Assert.Equal("1201", r.Data.Tabs[0].Items[0].Text);
    }

    [Fact] public void Load_CorruptLatestBackup_UsesNextOlder()
    {
        var s = Store();
        Directory.CreateDirectory(BackupDir);
        File.WriteAllText(Path.Combine(BackupDir, "todo-20261130.json"), TodoJson.Serialize(DataWith("1130")));
        File.WriteAllText(Path.Combine(BackupDir, "todo-20261201.json"), "{also broken");
        File.WriteAllText(s.DataPath, "{broken");
        var r = s.Load();
        Assert.Equal("todo-20261130.json", r.BackupName);
    }

    [Fact] public void Load_CorruptNoBackup_ReturnsDefaultAndKeepsBrokenCopy()
    {
        var s = Store();
        Directory.CreateDirectory(_dir);
        File.WriteAllText(s.DataPath, "{broken");
        var r = s.Load();
        Assert.False(r.RecoveredFromBackup);
        Assert.Single(r.Data.Tabs);
        Assert.Equal("{broken", File.ReadAllText(Path.Combine(_dir, "todo.corrupt-20261202.json")));
    }

    [Fact] public void BackupIfNeeded_OncePerDay_Keeps30()
    {
        var s = Store();
        s.Save(DataWith("a"));
        Directory.CreateDirectory(BackupDir);
        for (int d = 1; d <= 31; d++)
            File.WriteAllText(Path.Combine(BackupDir, $"todo-202610{d:00}.json"), "{}");
        s.BackupIfNeeded();
        s.BackupIfNeeded();
        var names = Directory.GetFiles(BackupDir).Select(Path.GetFileName).OrderBy(x => x).ToList();
        Assert.Equal(30, names.Count);
        Assert.Contains("todo-20261202.json", names);
        Assert.DoesNotContain("todo-20261001.json", names);
        Assert.DoesNotContain("todo-20261002.json", names);
    }

    [Fact] public void Settings_RoundTrip()
    {
        var s = Store();
        Assert.Equal(540, s.LoadSettings().Height); // 파일 없으면 기본값
        s.SaveSettings(new AppSettings { Left = 10, Top = 20, Height = 600, OpacityPercent = 80, Topmost = false });
        var back = s.LoadSettings();
        Assert.Equal(600, back.Height);
        Assert.Equal(80, back.OpacityPercent);
        Assert.False(back.Topmost);
    }
}
