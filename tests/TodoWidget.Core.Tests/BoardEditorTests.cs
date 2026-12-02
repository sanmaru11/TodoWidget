namespace TodoWidget.Core.Tests;

public class BoardEditorTests
{
    static readonly DateOnly Today = new(2026, 12, 2);

    static (BoardEditor ed, TodoData data, Tab tab) Make()
    {
        var data = TodoData.CreateDefault();
        int n = 0;
        var ed = new BoardEditor(data, new FixedClock(Today), () => "id" + (++n));
        return (ed, data, data.Tabs[0]);
    }

    [Fact] public void AddItem_NewCategory_AddsCategory()
    {
        var (ed, _, tab) = Make();
        var item = ed.AddItem(tab, "할 일", "테스트", ItemKind.Normal, false);
        Assert.NotNull(item);
        Assert.Equal(new[] { "테스트" }, tab.Categories);
        Assert.Equal(Today, item!.AddedDate);
        Assert.Contains(item, tab.Items);
    }

    [Fact] public void AddItem_Blank_ReturnsNull()
    {
        var (ed, _, tab) = Make();
        Assert.Null(ed.AddItem(tab, "   ", "", ItemKind.Normal, false));
        Assert.Empty(tab.Items);
    }

    [Fact] public void ToggleDone_SetsAndClearsToday()
    {
        var (ed, _, tab) = Make();
        var i = ed.AddItem(tab, "a", "", ItemKind.Normal, false)!;
        ed.ToggleDone(i);
        Assert.Equal(Today, i.DoneDate);
        ed.ToggleDone(i);
        Assert.Null(i.DoneDate);
    }

    [Fact] public void CycleKind_Wraps()
    {
        var (ed, _, tab) = Make();
        var i = ed.AddItem(tab, "a", "", ItemKind.Normal, false)!;
        ed.CycleKind(i); Assert.Equal(ItemKind.Request, i.Kind);
        ed.CycleKind(i); Assert.Equal(ItemKind.Issue, i.Kind);
        ed.CycleKind(i); Assert.Equal(ItemKind.Normal, i.Kind);
    }

    [Fact] public void AddNote_StampsToday()
    {
        var (ed, _, tab) = Make();
        var i = ed.AddItem(tab, "a", "", ItemKind.Normal, false)!;
        var n = ed.AddNote(i, "아이디어");
        Assert.Equal(Today, n!.Date);
        Assert.Single(i.Notes);
        Assert.Null(ed.AddNote(i, " "));
    }

    [Fact] public void EditText_BlankIgnored_ToggleLater()
    {
        var (ed, _, tab) = Make();
        var i = ed.AddItem(tab, "a", "", ItemKind.Normal, false)!;
        ed.EditText(i, "  "); Assert.Equal("a", i.Text);
        ed.EditText(i, "b"); Assert.Equal("b", i.Text);
        ed.ToggleLater(i); Assert.True(i.IsLater);
    }

    [Fact] public void DeleteItem_ThenRestore_SamePosition()
    {
        var (ed, _, tab) = Make();
        var a = ed.AddItem(tab, "a", "", ItemKind.Normal, false)!;
        var b = ed.AddItem(tab, "b", "", ItemKind.Normal, false)!;
        var c = ed.AddItem(tab, "c", "", ItemKind.Normal, false)!;
        var del = ed.DeleteItem(tab, b);
        Assert.Equal(new[] { a, c }, tab.Items);
        ed.Restore(del);
        Assert.Equal(new[] { a, b, c }, tab.Items);
    }

    [Fact] public void AddCategory_BlankOrDuplicate_Ignored()
    {
        var (ed, _, tab) = Make();
        Assert.False(ed.AddCategory(tab, "  "));
        Assert.True(ed.AddCategory(tab, "기능 구현"));
        Assert.False(ed.AddCategory(tab, "기능 구현"));
        Assert.Single(tab.Categories);
    }

    [Fact] public void RenameCategory_UpdatesItems()
    {
        var (ed, _, tab) = Make();
        ed.AddItem(tab, "a", "옛", ItemKind.Normal, false);
        Assert.True(ed.RenameCategory(tab, "옛", "새"));
        Assert.Equal(new[] { "새" }, tab.Categories);
        Assert.Equal("새", tab.Items[0].Category);
        ed.AddCategory(tab, "다른");
        Assert.False(ed.RenameCategory(tab, "새", "다른"));
        Assert.False(ed.RenameCategory(tab, "새", " "));
    }

    [Fact] public void MoveCategory_ClampsAtEdges()
    {
        var (ed, _, tab) = Make();
        ed.AddCategory(tab, "a"); ed.AddCategory(tab, "b");
        ed.MoveCategory(tab, "b", -1);
        Assert.Equal(new[] { "b", "a" }, tab.Categories);
        ed.MoveCategory(tab, "b", -1);
        Assert.Equal(new[] { "b", "a" }, tab.Categories);
    }

    [Fact] public void DeleteCategory_MoveItemsToNone()
    {
        var (ed, _, tab) = Make();
        ed.AddItem(tab, "a", "기능", ItemKind.Normal, false);
        ed.DeleteCategory(tab, "기능", deleteItems: false);
        Assert.Empty(tab.Categories);
        Assert.Equal("", tab.Items[0].Category);
    }

    [Fact] public void DeleteCategory_DeleteItems()
    {
        var (ed, _, tab) = Make();
        ed.AddItem(tab, "a", "기능", ItemKind.Normal, false);
        ed.AddItem(tab, "b", "", ItemKind.Normal, false);
        ed.DeleteCategory(tab, "기능", deleteItems: true);
        Assert.Equal(new[] { "b" }, tab.Items.Select(x => x.Text));
    }

    [Fact] public void AddTab_Blank_ReturnsNull_AndRenameRecolor()
    {
        var (ed, data, _) = Make();
        Assert.Null(ed.AddTab(" ", "sky"));
        var t = ed.AddTab("새 탭", "sky")!;
        Assert.Equal(2, data.Tabs.Count);
        ed.RenameTab(t, " "); Assert.Equal("새 탭", t.Name);
        ed.RenameTab(t, "이름"); Assert.Equal("이름", t.Name);
        ed.SetTabColor(t, "mint"); Assert.Equal("mint", t.ColorKey);
    }

    [Fact] public void DeleteTab_LastTab_Refused()
    {
        var (ed, data, tab) = Make();
        Assert.False(ed.DeleteTab(tab));
        Assert.Single(data.Tabs);
        var t2 = ed.AddTab("둘", "sky")!;
        Assert.True(ed.DeleteTab(t2));
        Assert.Single(data.Tabs);
    }

    [Fact] public void MoveTab_Swaps()
    {
        var (ed, data, first) = Make();
        var second = ed.AddTab("둘", "sky")!;
        ed.MoveTab(0, 1);
        Assert.Equal(new[] { second, first }, data.Tabs);
        ed.MoveTab(1, 1); // 범위 밖은 무시
        Assert.Equal(new[] { second, first }, data.Tabs);
    }
}
