using System.Globalization;
using ClosedXML.Excel;

namespace TodoWidget.Core;

public enum ExportRange { ThisMonth, Last3Months, All }

public class ExcelExporter
{
    const string GreenDone = "#A8E0B0", BlueOpen = "#9CCBF0", GrayLater = "#D5D9DE", Weekend = "#F2F2F2";
    const string DateFormat = "yyyy-mm-dd";

    readonly IClock _clock;
    public ExcelExporter(IClock clock) { _clock = clock; }

    public static string DefaultFileName(DateOnly today) =>
        $"업무현황_{today.ToString("yyMMdd", CultureInfo.InvariantCulture)}.xlsx";

    static DateOnly RangeStart(ExportRange range, DateOnly today) => range switch
    {
        ExportRange.ThisMonth => new DateOnly(today.Year, today.Month, 1),
        ExportRange.Last3Months => today.AddMonths(-3).AddDays(1),
        _ => DateOnly.MinValue
    };

    static string Status(Item i) => i.DoneDate != null ? "완료" : i.IsLater ? "보류" : "진행 중";
    static string KindText(Item i) => i.Kind switch { ItemKind.Request => "요청", ItemKind.Issue => "이슈", _ => "일반" };
    static string CategoryText(Item i) => i.Category.Length == 0 ? "분류 없음" : i.Category;
    static bool IsOpen(Item i) => i.DoneDate == null;

    public void Export(TodoData data, ExportRange range, string path)
    {
        var today = _clock.Today;
        var start = RangeStart(range, today);
        var all = data.Tabs.SelectMany(t => t.Items.Select(i => (Tab: t, Item: i))).ToList();

        using var wb = new XLWorkbook();
        WriteSummary(wb.AddWorksheet("요약"), data, today);
        WriteInProgress(wb.AddWorksheet("진행 중"), all.Where(x => IsOpen(x.Item)).ToList(), today);
        WriteDone(wb.AddWorksheet("완료"), all.Where(x => x.Item.DoneDate is DateOnly d && d >= start).ToList(), today);
        // 일정: 진행 중은 항상, 완료는 기간 안에서 끝난 것만
        WriteGantt(wb.AddWorksheet("일정"), all.Where(x => IsOpen(x.Item) || x.Item.DoneDate >= start).ToList(), start, today);
        WriteWeekly(wb.AddWorksheet("주간 기록"), data, start, today);
        wb.SaveAs(path);
    }

    // ---- 공통 ----
    static void Header(IXLWorksheet ws, int row, params string[] titles)
    {
        for (int c = 0; c < titles.Length; c++) ws.Cell(row, c + 1).Value = titles[c];
        var r = ws.Range(row, 1, row, titles.Length);
        r.Style.Font.Bold = true;
        r.Style.Fill.BackgroundColor = XLColor.FromHtml("#ECE6F0");
    }

    static void SetDate(IXLCell cell, DateOnly d)
    {
        cell.Value = d.ToDateTime(TimeOnly.MinValue);
        cell.Style.DateFormat.Format = DateFormat;
    }

    static string NotesText(Item i, DateOnly today) =>
        string.Join("\n", i.Notes.Select(n => $"{DateText.Short(n.Date, today)} {n.Text}"));

    static void Finish(IXLWorksheet ws, int headerRow, int cols, int lastRow)
    {
        ws.SheetView.FreezeRows(headerRow);
        ws.Range(headerRow, 1, Math.Max(lastRow, headerRow), cols).SetAutoFilter();
        ws.Columns(1, cols).AdjustToContents(headerRow, Math.Min(headerRow + 200, Math.Max(lastRow, headerRow)));
    }

    // ---- 요약 ----
    static void WriteSummary(IXLWorksheet ws, TodoData data, DateOnly today)
    {
        Header(ws, 1, "탭", "진행 중", "보류", "이번 주 완료", "이번 달 완료", "미처리 요청·이슈");
        int r = 2;
        foreach (var t in data.Tabs)
        {
            var open = t.Items.Where(IsOpen).ToList();
            var done = t.Items.Where(i => i.DoneDate != null).Select(i => i.DoneDate!.Value).ToList();
            ws.Cell(r, 1).Value = t.Name;
            ws.Cell(r, 2).Value = open.Count(i => !i.IsLater);
            ws.Cell(r, 3).Value = open.Count(i => i.IsLater);
            ws.Cell(r, 4).Value = done.Count(d => DateText.IsoWeek(d) == DateText.IsoWeek(today) && DateText.IsoWeekYear(d) == DateText.IsoWeekYear(today));
            ws.Cell(r, 5).Value = done.Count(d => d.Year == today.Year && d.Month == today.Month);
            ws.Cell(r, 6).Value = open.Count(i => i.Kind != ItemKind.Normal);
            r++;
        }
        ws.Columns(1, 6).AdjustToContents();
    }

    // ---- 진행 중 ----
    static void WriteInProgress(IXLWorksheet ws, List<(Tab Tab, Item Item)> rows, DateOnly today)
    {
        Header(ws, 1, "탭", "분류", "내용", "종류", "상태", "추가일", "경과일", "메모");
        int r = 2;
        foreach (var (t, i) in rows)
        {
            ws.Cell(r, 1).Value = t.Name;
            ws.Cell(r, 2).Value = CategoryText(i);
            ws.Cell(r, 3).Value = i.Text;
            ws.Cell(r, 4).Value = KindText(i);
            ws.Cell(r, 5).Value = Status(i);
            SetDate(ws.Cell(r, 6), i.AddedDate);
            ws.Cell(r, 7).Value = today.DayNumber - i.AddedDate.DayNumber;
            ws.Cell(r, 8).Value = NotesText(i, today);
            ws.Cell(r, 8).Style.Alignment.WrapText = true;
            r++;
        }
        Finish(ws, 1, 8, r - 1);
    }

    // ---- 완료 ----
    static void WriteDone(IXLWorksheet ws, List<(Tab Tab, Item Item)> rows, DateOnly today)
    {
        Header(ws, 1, "탭", "분류", "내용", "종류", "추가일", "완료일", "걸린 날", "메모");
        int r = 2;
        foreach (var (t, i) in rows.OrderByDescending(x => x.Item.DoneDate))
        {
            ws.Cell(r, 1).Value = t.Name;
            ws.Cell(r, 2).Value = CategoryText(i);
            ws.Cell(r, 3).Value = i.Text;
            ws.Cell(r, 4).Value = KindText(i);
            SetDate(ws.Cell(r, 5), i.AddedDate);
            SetDate(ws.Cell(r, 6), i.DoneDate!.Value);
            ws.Cell(r, 7).Value = i.DoneDate.Value.DayNumber - i.AddedDate.DayNumber;
            ws.Cell(r, 8).Value = NotesText(i, today);
            ws.Cell(r, 8).Style.Alignment.WrapText = true;
            r++;
        }
        Finish(ws, 1, 8, r - 1);
    }

    // ---- 일정(간트) ----
    static void WriteGantt(IXLWorksheet ws, List<(Tab Tab, Item Item)> rows, DateOnly rangeStart, DateOnly today)
    {
        const int first = 4; // 날짜 열 시작(D)
        var from = rows.Count == 0 ? today : rows.Min(x => x.Item.AddedDate);
        if (from < rangeStart) from = rangeStart;
        if (from > today) from = today;
        int days = today.DayNumber - from.DayNumber + 1;
        int lastCol = first + days - 1;
        int lastRow = 2 + rows.Count;

        Header(ws, 2, "탭", "내용", "상태");
        for (int d = 0; d < days; d++)
        {
            var date = from.AddDays(d);
            int col = first + d;
            if (d == 0 || date.Day == 1) ws.Cell(1, col).Value = $"{date.Month}월";
            ws.Cell(2, col).Value = date.Day;
            ws.Cell(2, col).Style.Font.Bold = true;
            ws.Cell(2, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Column(col).Width = 3.5;
            if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
                ws.Range(1, col, lastRow, col).Style.Fill.BackgroundColor = XLColor.FromHtml(Weekend);
        }

        int r = 3;
        foreach (var (t, i) in rows)
        {
            ws.Cell(r, 1).Value = t.Name;
            ws.Cell(r, 2).Value = i.Text;
            ws.Cell(r, 3).Value = Status(i);
            var color = i.DoneDate != null ? GreenDone : i.IsLater ? GrayLater : BlueOpen;
            var s = i.AddedDate > from ? i.AddedDate : from;
            var e = i.DoneDate is DateOnly done && done < today ? done : today;
            if (s <= e)
                ws.Range(r, first + (s.DayNumber - from.DayNumber), r, first + (e.DayNumber - from.DayNumber))
                  .Style.Fill.BackgroundColor = XLColor.FromHtml(color);
            r++;
        }

        // 오늘 열 왼쪽 굵은 선(오늘은 항상 마지막 열)
        ws.Range(1, lastCol, lastRow, lastCol).Style.Border.LeftBorder = XLBorderStyleValues.Thick;

        ws.SheetView.FreezeRows(2);
        ws.SheetView.FreezeColumns(3);
        ws.Range(2, 1, lastRow, lastCol).SetAutoFilter();
        ws.Columns(1, 3).AdjustToContents(2, Math.Min(lastRow, 202));
    }

    // ---- 주간 기록 ----
    static void WriteWeekly(IXLWorksheet ws, TodoData data, DateOnly start, DateOnly today)
    {
        Header(ws, 1, "주", "탭", "추가된 일", "완료된 일", "메모");

        var dates = new List<DateOnly>();
        foreach (var i in data.Tabs.SelectMany(t => t.Items))
        {
            if (i.AddedDate >= start) dates.Add(i.AddedDate);
            if (i.DoneDate is DateOnly d && d >= start) dates.Add(d);
            dates.AddRange(i.Notes.Where(n => n.Date >= start).Select(n => n.Date));
        }
        var weeks = dates
            .GroupBy(d => (Year: DateText.IsoWeekYear(d), Week: DateText.IsoWeek(d)))
            .OrderByDescending(g => g.Key.Year).ThenByDescending(g => g.Key.Week);

        int r = 2;
        foreach (var w in weeks)
        {
            bool InWeek(DateOnly d) => d >= start && DateText.IsoWeekYear(d) == w.Key.Year && DateText.IsoWeek(d) == w.Key.Week;
            foreach (var t in data.Tabs)
            {
                var added = t.Items.Where(i => InWeek(i.AddedDate)).Select(i => i.Text).ToList();
                var done = t.Items.Where(i => i.DoneDate is DateOnly d && InWeek(d)).Select(i => i.Text).ToList();
                var notes = t.Items.SelectMany(i => i.Notes.Where(n => InWeek(n.Date))
                    .Select(n => $"{DateText.Short(n.Date, today)} {i.Text}: {n.Text}")).ToList();
                if (added.Count + done.Count + notes.Count == 0) continue;

                ws.Cell(r, 1).Value = DateText.WeekLabel(w.First());
                ws.Cell(r, 2).Value = t.Name;
                ws.Cell(r, 3).Value = string.Join("\n", added);
                ws.Cell(r, 4).Value = string.Join("\n", done);
                ws.Cell(r, 5).Value = string.Join("\n", notes);
                ws.Range(r, 3, r, 5).Style.Alignment.WrapText = true;
                ws.Range(r, 1, r, 5).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
                r++;
            }
        }
        Finish(ws, 1, 5, r - 1);
    }
}
