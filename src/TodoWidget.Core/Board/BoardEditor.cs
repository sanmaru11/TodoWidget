namespace TodoWidget.Core;

public class DeletedItem
{
    public Tab Tab { get; set; } = null!;
    public Item Item { get; set; } = null!;
    public int Index { get; set; }
}

public class DeletedRoutine
{
    public Routine Routine { get; set; } = null!;
    public int Index { get; set; }
}

public class BoardEditor
{
    readonly TodoData _data;
    readonly IClock _clock;
    readonly Func<string> _newId;

    public BoardEditor(TodoData data, IClock clock, Func<string> newId)
    {
        _data = data; _clock = clock; _newId = newId;
    }

    // ---- 항목 ----
    public Item? AddItem(Tab tab, string text, string category, ItemKind kind, bool isLater)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return null;
        category = (category ?? "").Trim();
        if (category.Length > 0) AddCategory(tab, category); // 이미 있으면 무시됨
        var item = new Item
        {
            Id = _newId(), Text = text, Category = category, Kind = kind,
            IsLater = isLater, AddedDate = _clock.Today
        };
        tab.Items.Add(item);
        return item;
    }

    public void ToggleDone(Item item) => item.DoneDate = item.DoneDate == null ? _clock.Today : null;

    public void EditText(Item item, string text)
    {
        text = (text ?? "").Trim();
        if (text.Length > 0) item.Text = text;
    }

    public void ToggleLater(Item item) => item.IsLater = !item.IsLater;

    public void CycleKind(Item item) =>
        item.Kind = item.Kind switch { ItemKind.Normal => ItemKind.Request, ItemKind.Request => ItemKind.Issue, _ => ItemKind.Normal };

    public Note? AddNote(Item item, string text)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return null;
        var note = new Note { Date = _clock.Today, Text = text };
        item.Notes.Add(note);
        return note;
    }

    public DeletedItem DeleteItem(Tab tab, Item item)
    {
        var d = new DeletedItem { Tab = tab, Item = item, Index = tab.Items.IndexOf(item) };
        tab.Items.Remove(item);
        return d;
    }

    public void Restore(DeletedItem d)
    {
        var index = Math.Clamp(d.Index, 0, d.Tab.Items.Count);
        d.Tab.Items.Insert(index, d.Item);
        // 그 사이 분류가 지워졌다면 다시 만든다
        if (d.Item.Category.Length > 0) AddCategory(d.Tab, d.Item.Category);
    }

    // ---- 분류 ----
    public bool AddCategory(Tab tab, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0 || tab.Categories.Contains(name)) return false;
        tab.Categories.Add(name);
        return true;
    }

    public bool RenameCategory(Tab tab, string oldName, string newName)
    {
        newName = (newName ?? "").Trim();
        var idx = tab.Categories.IndexOf(oldName);
        if (idx < 0 || newName.Length == 0) return false;
        if (newName == oldName) return true;
        if (tab.Categories.Contains(newName)) return false;
        tab.Categories[idx] = newName;
        foreach (var i in tab.Items.Where(i => i.Category == oldName)) i.Category = newName;
        return true;
    }

    public void MoveCategory(Tab tab, string name, int delta)
    {
        var from = tab.Categories.IndexOf(name);
        var to = from + delta;
        if (from < 0 || to < 0 || to >= tab.Categories.Count) return;
        tab.Categories.RemoveAt(from);
        tab.Categories.Insert(to, name);
    }

    public void DeleteCategory(Tab tab, string name, bool deleteItems)
    {
        if (!tab.Categories.Remove(name)) return;
        if (deleteItems) tab.Items.RemoveAll(i => i.Category == name);
        else foreach (var i in tab.Items.Where(i => i.Category == name)) i.Category = "";
    }

    // ---- 탭 ----
    public Tab? AddTab(string name, string colorKey)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) return null;
        var tab = new Tab { Id = _newId(), Name = name, ColorKey = colorKey };
        _data.Tabs.Add(tab);
        return tab;
    }

    public void RenameTab(Tab tab, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length > 0) tab.Name = name;
    }

    public void SetTabColor(Tab tab, string key) => tab.ColorKey = key;

    public void MoveTab(int index, int delta)
    {
        var to = index + delta;
        if (index < 0 || index >= _data.Tabs.Count || to < 0 || to >= _data.Tabs.Count) return;
        var t = _data.Tabs[index];
        _data.Tabs.RemoveAt(index);
        _data.Tabs.Insert(to, t);
    }

    public bool DeleteTab(Tab tab)
    {
        if (_data.Tabs.Count <= 1) return false;
        return _data.Tabs.Remove(tab);
    }

    // ---- 루틴 ----
    public Routine? AddRoutine(string text, IEnumerable<DayOfWeek> days)
    {
        text = (text ?? "").Trim();
        var list = days.Distinct().ToList();
        if (text.Length == 0 || list.Count == 0) return null;
        var r = new Routine { Id = _newId(), Text = text, Days = list, AddedDate = _clock.Today };
        _data.Routines.Add(r);
        return r;
    }

    public bool EditRoutine(Routine r, string text, IEnumerable<DayOfWeek> days)
    {
        text = (text ?? "").Trim();
        var list = days.Distinct().ToList();
        if (text.Length == 0 || list.Count == 0) return false;
        r.Text = text;
        r.Days = list;
        return true;
    }

    /// <summary>그 회차(DueDate) 체크를 켜고 끈다. 지연 줄도 같은 방식.</summary>
    public void ToggleRoutine(RoutineEntry e)
    {
        if (e.Routine.Checks.RemoveAll(c => c.DueDate == e.DueDate) > 0) return;
        e.Routine.Checks.Add(new RoutineCheck { DueDate = e.DueDate, DoneDate = _clock.Today });
    }

    public DeletedRoutine DeleteRoutine(Routine r)
    {
        var d = new DeletedRoutine { Routine = r, Index = _data.Routines.IndexOf(r) };
        _data.Routines.Remove(r);
        return d;
    }

    public void Restore(DeletedRoutine d) =>
        _data.Routines.Insert(Math.Clamp(d.Index, 0, _data.Routines.Count), d.Routine);
}
