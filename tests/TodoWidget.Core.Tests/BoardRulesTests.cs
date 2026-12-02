namespace TodoWidget.Core.Tests;

public class BoardRulesTests
{
    static readonly DateOnly Today = new(2026, 12, 2);

    static Item I(string text, string cat = "", DateOnly? done = null, ItemKind kind = ItemKind.Normal) =>
        new Item { Id = text, Text = text, Category = cat, Kind = kind, AddedDate = new DateOnly(2026, 11, 1), DoneDate = done };

    static Tab T(params Item[] items)
    {
        var t = new Tab { Id = "t", Name = "탭" };
        t.Items.AddRange(items);
        return t;
    }

    [Fact] public void VisibleItems_DoneToday_Stays()
    {
        var tab = T(I("a", done: Today));
        var groups = BoardRules.VisibleGroups(tab, Today);
        Assert.Single(groups);
        Assert.Equal("a", groups[0].Items[0].Text);
    }

    [Fact] public void VisibleItems_DoneYesterday_MovesToArchive()
    {
        var tab = T(I("a", done: new DateOnly(2026, 12, 1)));
        Assert.Empty(BoardRules.VisibleGroups(tab, Today));
        var archive = BoardRules.Archive(tab, Today);
        Assert.Equal(new DateOnly(2026, 12, 1), archive[0].DoneDate);
        // 자정 넘김 재계산: 시계만 바꾸면 같은 데이터가 다시 보인다
        Assert.Single(BoardRules.VisibleGroups(tab, new DateOnly(2026, 12, 1)));
        Assert.Empty(BoardRules.Archive(tab, new DateOnly(2026, 12, 1)));
    }

    [Fact] public void Archive_NewestFirst()
    {
        var tab = T(I("old", done: new DateOnly(2026, 11, 19)), I("new", done: new DateOnly(2026, 11, 28)));
        var a = BoardRules.Archive(tab, Today);
        Assert.Equal(new[] { new DateOnly(2026, 11, 28), new DateOnly(2026, 11, 19) }, a.Select(x => x.DoneDate));
    }

    [Fact] public void VisibleGroups_EmptyNamedCategory_Included()
    {
        var tab = T();
        tab.Categories.Add("문서 작업");
        var g = BoardRules.VisibleGroups(tab, Today);
        Assert.Single(g);
        Assert.Equal("문서 작업", g[0].Name);
        Assert.True(g[0].IsEmpty);
    }

    [Fact] public void VisibleGroups_Uncategorized_Last()
    {
        var tab = T(I("x"), I("y", "기능"));
        tab.Categories.Add("기능");
        var g = BoardRules.VisibleGroups(tab, Today);
        Assert.Equal(new[] { "기능", "" }, g.Select(x => x.Name));
    }

    [Fact] public void ProgressText_CountsArchived()
    {
        var tab = T(I("1"), I("2"), I("3"), I("4"), I("5", done: Today), I("6", done: new DateOnly(2026, 11, 28)));
        Assert.Equal("6개 중 2개 완료", BoardRules.ProgressText(tab));
        Assert.Equal("", BoardRules.ProgressText(T()));
    }

    [Fact] public void HasOpenRequest_IgnoresDone()
    {
        Assert.False(BoardRules.HasOpenRequest(T(I("r", done: Today, kind: ItemKind.Request))));
        Assert.True(BoardRules.HasOpenRequest(T(I("r", kind: ItemKind.Request))));
        Assert.False(BoardRules.HasOpenRequest(T(I("i", kind: ItemKind.Issue))));
    }
}
