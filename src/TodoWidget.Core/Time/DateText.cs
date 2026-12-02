using System.Globalization;

namespace TodoWidget.Core;

public static class DateText
{
    /// <summary>올해면 M/D, 아니면 YY/M/D.</summary>
    public static string Short(DateOnly d, DateOnly today) =>
        d.Year == today.Year ? $"{d.Month}/{d.Day}" : $"{d.Year % 100}/{d.Month}/{d.Day}";

    public static string ItemDates(Item item, DateOnly today)
    {
        var added = Short(item.AddedDate, today);
        return item.DoneDate is DateOnly done
            ? $"{added} 추가, {Short(done, today)} 완료"
            : $"{added} 추가";
    }

    public static int IsoWeek(DateOnly d) => ISOWeek.GetWeekOfYear(d.ToDateTime(TimeOnly.MinValue));

    public static int IsoWeekYear(DateOnly d) => ISOWeek.GetYear(d.ToDateTime(TimeOnly.MinValue));

    public static string WeekLabel(DateOnly d) => $"W{IsoWeek(d):00}";
}
