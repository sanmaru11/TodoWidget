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

public class TodoData
{
    public int Version { get; set; } = 1;
    public List<Tab> Tabs { get; set; } = new();

    public static TodoData CreateDefault() => new()
    {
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
