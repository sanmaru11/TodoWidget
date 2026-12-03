namespace TodoWidget.Core.Tests;

public class CompatibilityTests : IDisposable
{
    static readonly DateOnly Today = new(2026, 12, 2);
    readonly string _dir = Path.Combine(Path.GetTempPath(), "todowidget-compat-" + Guid.NewGuid().ToString("N"));
    TodoStore Store() => new(_dir, new FixedClock(Today));
    string DataFile => Path.Combine(_dir, "todo.json");
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    void Write(string json) { Directory.CreateDirectory(_dir); File.WriteAllText(DataFile, json); }

    // v1.0.0이 실제로 저장하던 형태(고정). 앞으로 모델이 바뀌어도 이 파일은 계속 읽혀야 한다.
    const string V1File = @"{
  ""Version"": 1,
  ""Tabs"": [ { ""Id"": ""t1"", ""Name"": ""할 일"", ""ColorKey"": ""sky"", ""Categories"": [""기능""],
    ""Items"": [ { ""Id"": ""a"", ""Text"": ""옛 항목"", ""Category"": ""기능"", ""Kind"": ""Request"", ""IsLater"": true,
      ""AddedDate"": ""2026-11-20"", ""DoneDate"": ""2026-11-28"", ""Notes"": [ { ""Date"": ""2026-11-25"", ""Text"": ""메모"" } ] } ] } ]
}";

    [Fact] public void V1File_Loads()
    {
        Write(V1File);
        var r = Store().Load();
        Assert.False(r.RecoveredFromBackup);
        var item = r.Data.Tabs[0].Items[0];
        Assert.Equal("옛 항목", item.Text);
        Assert.Equal(ItemKind.Request, item.Kind);
        Assert.Equal("메모", item.Notes[0].Text);
        Assert.Empty(r.Data.Routines); // 루틴이 생기기 전 파일
    }

    [Fact] public void MissingOptionalFields_UseDefaults()
    {
        Write(@"{ ""Tabs"": [ { ""Id"": ""t1"", ""Name"": ""x"", ""Items"": [ { ""Id"": ""a"", ""Text"": ""t"", ""AddedDate"": ""2026-11-20"" } ] } ] }");
        var r = Store().Load();
        Assert.False(r.RecoveredFromBackup);
        Assert.Equal(1, r.Data.Version);
        Assert.Equal("default", r.Data.Tabs[0].ColorKey);
        Assert.Empty(r.Data.Tabs[0].Items[0].Notes);
    }

    [Fact] public void UnknownFields_AreIgnored()
    {
        Write(@"{ ""Version"": 1, ""Future"": 5, ""Tabs"": [ { ""Id"": ""t1"", ""Name"": ""x"", ""Pinned"": true } ] }");
        var r = Store().Load();
        Assert.False(r.RecoveredFromBackup);
        Assert.Equal("x", r.Data.Tabs[0].Name);
    }

    [Fact] public void NewerFile_IsKeptAsCopy_BeforeOldAppCanOverwriteIt()
    {
        Write(@"{ ""Version"": 99, ""Tabs"": [ { ""Id"": ""t1"", ""Name"": ""미래"" } ] }");
        var r = Store().Load();
        Assert.False(r.RecoveredFromBackup);
        Assert.True(r.NewerThanApp);
        Assert.Contains("미래", File.ReadAllText(Path.Combine(_dir, "todo.from-v99.json")));
    }

    [Fact] public void Save_StampsCurrentVersion()
    {
        var d = TodoData.CreateDefault();
        d.Version = 0;
        Store().Save(d);
        Assert.Contains($"\"Version\": {TodoData.CurrentVersion}", File.ReadAllText(DataFile));
    }

    [Fact] public void Store_Migrates_KeepsOriginal_AndSavesUpgraded()
    {
        Write(V1File);
        var steps = new List<Action<TodoData>> { d => d.Tabs[0].Name += "(v2)" };
        var r = new TodoStore(_dir, new FixedClock(Today), steps).Load();
        Assert.Equal("할 일(v2)", r.Data.Tabs[0].Name);
        Assert.Contains("\"Name\": \"할 일\"", File.ReadAllText(Path.Combine(_dir, "todo.before-v2.json"))); // 원본 그대로
        Assert.Contains("\"Version\": 2", File.ReadAllText(DataFile));
        // 다시 열어도 단계가 또 실행되지 않는다
        var again = new TodoStore(_dir, new FixedClock(Today), steps).Load();
        Assert.Equal("할 일(v2)", again.Data.Tabs[0].Name);
    }

    [Fact] public void Migration_RunsInOrder_AndOldFileIsKeptBeforeIt()
    {
        var steps = new List<Action<TodoData>>
        {
            d => d.Tabs[0].Name += "+2",  // 1 -> 2
            d => d.Tabs[0].Name += "+3"   // 2 -> 3
        };
        var data = TodoJson.Deserialize(@"{ ""Version"": 1, ""Tabs"": [ { ""Id"": ""t1"", ""Name"": ""n"" } ] }");
        TodoMigrations.Apply(data, steps);
        Assert.Equal("n+2+3", data.Tabs[0].Name);
        Assert.Equal(3, data.Version);
    }

    [Fact] public void Migration_SkipsStepsAlreadyApplied()
    {
        var steps = new List<Action<TodoData>> { d => d.Tabs[0].Name += "+2", d => d.Tabs[0].Name += "+3" };
        var data = TodoJson.Deserialize(@"{ ""Version"": 2, ""Tabs"": [ { ""Id"": ""t1"", ""Name"": ""n"" } ] }");
        TodoMigrations.Apply(data, steps);
        Assert.Equal("n+3", data.Tabs[0].Name);
    }
}
