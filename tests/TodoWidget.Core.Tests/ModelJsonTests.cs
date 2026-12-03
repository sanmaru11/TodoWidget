namespace TodoWidget.Core.Tests;

public class ModelJsonTests
{
    [Fact]
    public void RoundTrip_PreservesItemAndNotes()
    {
        var d = TodoData.CreateDefault();
        d.Tabs[0].Categories.Add("기능 구현");
        d.Tabs[0].Items.Add(new Item
        {
            Id = "a", Text = "4전극법", Category = "기능 구현", Kind = ItemKind.Request,
            AddedDate = new DateOnly(2026, 11, 20), DoneDate = new DateOnly(2026, 11, 28),
            Notes = new List<Note> { new Note { Date = new DateOnly(2026, 11, 25), Text = "메모" } }
        });
        var json = TodoJson.Serialize(d);
        Assert.Contains("\"2026-11-20\"", json);
        Assert.Contains("\"Request\"", json);
        var back = TodoJson.Deserialize(json);
        Assert.Equal("기능 구현", back.Tabs[0].Items[0].Category);
        Assert.Equal(ItemKind.Request, back.Tabs[0].Items[0].Kind);
        Assert.Equal(new DateOnly(2026, 11, 28), back.Tabs[0].Items[0].DoneDate);
        Assert.Equal("메모", back.Tabs[0].Items[0].Notes[0].Text);
    }

    [Fact]
    public void CreateDefault_HasSingleTab()
    {
        var d = TodoData.CreateDefault();
        Assert.Single(d.Tabs);
        Assert.Equal("할 일", d.Tabs[0].Name);
        Assert.Equal("default", d.Tabs[0].ColorKey);
    }

    [Fact]
    public void Palette_Sky_MatchesSpec()
    {
        var c = Palette.Get("sky");
        Assert.Equal("#C4ECF7", c.Bg);
        Assert.Equal("#3AAFD6", c.Mid);
        Assert.Equal("#1A6F8C", c.Ink);
    }

    [Fact]
    public void RoundTrip_PreservesRoutines()
    {
        var d = TodoData.CreateDefault();
        d.Routines.Add(new Routine { Id = "r", Text = "메일 보고", Days = { DayOfWeek.Monday },
            AddedDate = new DateOnly(2026, 12, 1),
            Checks = { new RoutineCheck { DueDate = new DateOnly(2026, 12, 7), DoneDate = new DateOnly(2026, 12, 8) } } });
        var json = TodoJson.Serialize(d);
        Assert.Contains("\"Monday\"", json);
        var r = Assert.Single(TodoJson.Deserialize(json).Routines);
        Assert.Equal(DayOfWeek.Monday, Assert.Single(r.Days));
        Assert.Equal(new DateOnly(2026, 12, 8), Assert.Single(r.Checks).DoneDate);
    }
}
