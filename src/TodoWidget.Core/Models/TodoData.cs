using System.Text.Json;
using System.Text.Json.Serialization;

namespace TodoWidget.Core;

public enum ItemKind { Normal, Request, Issue }

public class Note
{
    public DateOnly Date { get; set; }
    public string Text { get; set; } = "";
}

public class Item
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
    /// <summary>"" = 분류 없음</summary>
    public string Category { get; set; } = "";
    public ItemKind Kind { get; set; } = ItemKind.Normal;
    public bool IsLater { get; set; }
    public DateOnly AddedDate { get; set; }
    public DateOnly? DoneDate { get; set; }
    public List<Note> Notes { get; set; } = new();
}

public class Tab
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ColorKey { get; set; } = "default";
    public List<string> Categories { get; set; } = new();
    public List<Item> Items { get; set; } = new();
}

public class RoutineCheck
{
    /// <summary>해야 했던 날</summary>
    public DateOnly DueDate { get; set; }
    /// <summary>체크한 날</summary>
    public DateOnly DoneDate { get; set; }
}

/// <summary>정해진 요일마다 할 일. 탭과 상관없이 따로 있다(스펙 5.9).</summary>
public class Routine
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
    /// <summary>7개면 매일</summary>
    public List<DayOfWeek> Days { get; set; } = new();
    public DateOnly AddedDate { get; set; }
    public List<RoutineCheck> Checks { get; set; } = new();
}

public class TodoData
{
    /// <summary>저장 형식의 현재 버전. 모델 구조를 바꾸는 릴리스에서만 올리고, TodoMigrations에 이전 단계를 추가한다.</summary>
    public static int CurrentVersion => TodoMigrations.CurrentVersion;

    /// <summary>파일에 Version이 없으면 1(첫 릴리스)로 본다.</summary>
    public int Version { get; set; } = 1;
    public List<Tab> Tabs { get; set; } = new();
    /// <summary>필드 추가라 옛 파일은 빈 목록으로 읽힌다(변환 단계 불필요).</summary>
    public List<Routine> Routines { get; set; } = new();

    public static TodoData CreateDefault() => new()
    {
        Version = CurrentVersion,
        Tabs = { new Tab { Id = Guid.NewGuid().ToString("N"), Name = "할 일", ColorKey = "default" } }
    };
}

public static class TodoJson
{
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // 한글을 \uXXXX로 바꾸지 않고 그대로 저장
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(TodoData data) => JsonSerializer.Serialize(data, Options);

    public static TodoData Deserialize(string json) =>
        JsonSerializer.Deserialize<TodoData>(json, Options) ?? throw new JsonException("빈 데이터");
}
