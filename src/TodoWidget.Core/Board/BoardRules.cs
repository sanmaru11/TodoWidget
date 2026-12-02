namespace TodoWidget.Core;

public class CategoryGroup
{
    /// <summary>"" = 분류 없음</summary>
    public string Name { get; set; } = "";
    public List<Item> Items { get; set; } = new();
    public bool IsEmpty => Items.Count == 0;
}

public class ArchiveGroup
{
    public DateOnly DoneDate { get; set; }
    public List<Item> Items { get; set; } = new();
}

public static class BoardRules
{
    // 오늘 이전에 완료된 것만 "지난 완료". 오늘(또는 시계가 되돌려져 미래인 날짜) 완료는 제자리.
    static bool IsArchived(Item i, DateOnly today) => i.DoneDate is DateOnly d && d < today;

    public static List<CategoryGroup> VisibleGroups(Tab tab, DateOnly today)
    {
        var visible = tab.Items.Where(i => !IsArchived(i, today)).ToList();
        var groups = tab.Categories
            .Select(c => new CategoryGroup { Name = c, Items = visible.Where(i => i.Category == c).ToList() })
            .ToList();
        // 분류 없음 + 목록에 없는 분류 이름을 가진 항목(깨진 데이터)도 마지막 그룹에 모은다
        var rest = visible.Where(i => !tab.Categories.Contains(i.Category)).ToList();
        if (rest.Count > 0) groups.Add(new CategoryGroup { Name = "", Items = rest });
        return groups;
    }

    public static List<ArchiveGroup> Archive(Tab tab, DateOnly today) =>
        tab.Items.Where(i => IsArchived(i, today))
            .GroupBy(i => i.DoneDate!.Value)
            .OrderByDescending(g => g.Key)
            .Select(g => new ArchiveGroup { DoneDate = g.Key, Items = g.ToList() })
            .ToList();

    public static string ProgressText(Tab tab) =>
        tab.Items.Count == 0 ? "" : $"{tab.Items.Count}개 중 {tab.Items.Count(i => i.DoneDate != null)}개 완료";

    public static bool HasOpenRequest(Tab tab) =>
        tab.Items.Any(i => i.DoneDate == null && i.Kind == ItemKind.Request);
}
