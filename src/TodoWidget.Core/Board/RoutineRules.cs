namespace TodoWidget.Core;

public class RoutineEntry
{
    public Routine Routine { get; set; } = null!;
    public DateOnly DueDate { get; set; }
    public bool IsLate { get; set; }
    public bool IsDone { get; set; }
    public string DaysText { get; set; } = "";
    /// <summary>"12/7 못 함", 지연이 아니면 ""</summary>
    public string LateText { get; set; } = "";
}

public static class RoutineRules
{
    static readonly DayOfWeek[] Week =
        { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };
    static readonly string[] Names = { "월", "화", "수", "목", "금", "토", "일" };

    public static bool IsDue(Routine r, DateOnly d) => d >= r.AddedDate && r.Days.Contains(d.DayOfWeek);

    /// <summary>카드에 보일 줄. 지연 줄 먼저, 그다음 오늘 줄.</summary>
    public static List<RoutineEntry> Today(TodoData data, DateOnly today)
    {
        var late = new List<RoutineEntry>();
        var due = new List<RoutineEntry>();
        foreach (var r in data.Routines)
        {
            if (IsDue(r, today))
            {
                due.Add(Entry(r, today, today, false, Check(r, today) != null));
                continue;
            }
            // 오늘이 해야 하는 날이 아니면, 그 전 마지막 해야 했던 날이 지연 후보(다음 해야 하는 날 전까지)
            var p = LastDueBefore(r, today);
            if (p == null) continue;
            var c = Check(r, p.Value);
            if (c == null) late.Add(Entry(r, p.Value, today, true, false));
            else if (c.DoneDate == today) late.Add(Entry(r, p.Value, today, true, true)); // 체크한 날은 남는다
        }
        late.AddRange(due);
        return late;
    }

    public static string HeaderText(List<RoutineEntry> entries)
    {
        var n = entries.Count(e => !e.IsDone);
        return n > 0 ? $"오늘 루틴 · {n}개 남음" : "오늘 루틴 · 다 했어요";
    }

    public static string StripText(List<RoutineEntry> entries) => $"루틴 · {entries.Count(e => !e.IsDone)}개 남음";

    public static string DaysText(IEnumerable<DayOfWeek> days)
    {
        var set = days.ToHashSet();
        if (set.Count == 7) return "매일";
        return "매주 " + string.Join(" ", Enumerable.Range(0, 7).Where(i => set.Contains(Week[i])).Select(i => Names[i]));
    }

    static RoutineCheck? Check(Routine r, DateOnly due) => r.Checks.FirstOrDefault(c => c.DueDate == due);

    static DateOnly? LastDueBefore(Routine r, DateOnly today)
    {
        for (var d = today.AddDays(-1); d >= r.AddedDate && d > today.AddDays(-8); d = d.AddDays(-1))
            if (IsDue(r, d)) return d;
        return null;
    }

    static RoutineEntry Entry(Routine r, DateOnly due, DateOnly today, bool late, bool done) => new()
    {
        Routine = r, DueDate = due, IsLate = late, IsDone = done,
        DaysText = DaysText(r.Days),
        LateText = late ? $"{DateText.Short(due, today)} 못 함" : ""
    };
}
