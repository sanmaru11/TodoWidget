using ClosedXML.Excel;

namespace TodoWidget.Core.Tests;

public class ExcelExporterTests : IDisposable
{
    static readonly DateOnly Today = new(2026, 12, 2);
    readonly string _dir = Path.Combine(Path.GetTempPath(), "todowidget-xl-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    static TodoData Sample()
    {
        var tab = new Tab { Id = "t", Name = "SW", ColorKey = "sky", Categories = { "기능" } };
        tab.Items.Add(new Item
        {
            Id = "a", Text = "완료건", Category = "기능", Kind = ItemKind.Request,
            AddedDate = new DateOnly(2026, 11, 24), DoneDate = new DateOnly(2026, 11, 28),
            Notes = { new Note { Date = new DateOnly(2026, 11, 25), Text = "첫 메모" }, new Note { Date = new DateOnly(2026, 12, 1), Text = "둘째 메모" } }
        });
        tab.Items.Add(new Item { Id = "b", Text = "진행건", Kind = ItemKind.Issue, AddedDate = new DateOnly(2026, 11, 30) });
        tab.Items.Add(new Item { Id = "c", Text = "보류건", IsLater = true, AddedDate = new DateOnly(2026, 11, 20) });
        tab.Items.Add(new Item { Id = "d", Text = "오래된 완료", AddedDate = new DateOnly(2026, 11, 10), DoneDate = new DateOnly(2026, 11, 19) });
        return new TodoData { Tabs = { tab } };
    }

    XLWorkbook Export(ExportRange range)
    {
        var path = Path.Combine(_dir, "out.xlsx");
        Directory.CreateDirectory(_dir);
        new ExcelExporter(new FixedClock(Today)).Export(Sample(), range, path);
        return new XLWorkbook(path);
    }

    static int FindRow(IXLWorksheet ws, int col, string text)
    {
        for (int r = 1; r <= ws.LastRowUsed()!.RowNumber(); r++)
            if (ws.Cell(r, col).GetString() == text) return r;
        return -1;
    }

    static int Argb(XLColor c) => c.Color.ToArgb();

    [Fact] public void Export_CreatesFiveSheetsInOrder()
    {
        using var wb = Export(ExportRange.All);
        Assert.Equal(new[] { "요약", "진행 중", "완료", "일정", "주간 기록" }, wb.Worksheets.Select(w => w.Name));
    }

    [Fact] public void Summary_CountsPerTab()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("요약");
        Assert.Equal("SW", ws.Cell(2, 1).GetString());
        Assert.Equal(new[] { 1, 1, 0, 0, 1 }, Enumerable.Range(2, 5).Select(c => (int)ws.Cell(2, c).GetDouble()));
    }

    [Fact] public void InProgress_LaterIsBoryu()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("진행 중");
        Assert.Equal("보류", ws.Cell(FindRow(ws, 3, "보류건"), 5).GetString());
        Assert.Equal("진행 중", ws.Cell(FindRow(ws, 3, "진행건"), 5).GetString());
        Assert.Equal("이슈", ws.Cell(FindRow(ws, 3, "진행건"), 4).GetString());
        Assert.Equal(2, (int)ws.Cell(FindRow(ws, 3, "진행건"), 7).GetDouble()); // 11/30 → 12/2
    }

    [Fact] public void Done_SortedNewestFirstWithDays()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("완료");
        Assert.Equal(new DateTime(2026, 11, 28), ws.Cell(2, 6).GetDateTime());
        Assert.Equal(4, (int)ws.Cell(2, 7).GetDouble()); // 11/24 → 11/28
        Assert.Equal(new DateTime(2026, 11, 19), ws.Cell(3, 6).GetDateTime());
    }

    [Fact] public void Notes_JoinedWithDates()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("완료");
        Assert.Equal("11/25 첫 메모\n12/1 둘째 메모", ws.Cell(2, 8).GetString());
    }

    // 일정 시트: 대상 항목 최소 추가일이 11/10이므로 날짜 열은 D(4)열 = 11/10
    static int GanttCol(DateOnly d) => 4 + (d.DayNumber - new DateOnly(2026, 11, 10).DayNumber);

    [Fact] public void Gantt_DoneCellsGreen()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("일정");
        var row = FindRow(ws, 2, "완료건");
        var green = Argb(XLColor.FromHtml("#A8E0B0"));
        Assert.Equal(green, Argb(ws.Cell(row, GanttCol(new DateOnly(2026, 11, 24))).Style.Fill.BackgroundColor));
        Assert.Equal(green, Argb(ws.Cell(row, GanttCol(new DateOnly(2026, 11, 28))).Style.Fill.BackgroundColor));
        Assert.NotEqual(green, Argb(ws.Cell(row, GanttCol(new DateOnly(2026, 11, 29))).Style.Fill.BackgroundColor));
        Assert.NotEqual(green, Argb(ws.Cell(row, GanttCol(new DateOnly(2026, 11, 23))).Style.Fill.BackgroundColor));
    }

    [Fact] public void Gantt_OpenRunsToToday_LaterIsGray()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("일정");
        var blue = Argb(XLColor.FromHtml("#9CCBF0"));
        var gray = Argb(XLColor.FromHtml("#D5D9DE"));
        Assert.Equal(blue, Argb(ws.Cell(FindRow(ws, 2, "진행건"), GanttCol(Today)).Style.Fill.BackgroundColor));
        Assert.Equal(gray, Argb(ws.Cell(FindRow(ws, 2, "보류건"), GanttCol(Today)).Style.Fill.BackgroundColor));
        Assert.Equal("12월", ws.Cell(1, GanttCol(new DateOnly(2026, 12, 1))).GetString());
        Assert.Equal(2, (int)ws.Cell(2, GanttCol(Today)).GetDouble());
    }

    [Fact] public void Weekly_GroupsByIsoWeek()
    {
        using var wb = Export(ExportRange.All);
        var ws = wb.Worksheet("주간 기록");
        var row = FindRow(ws, 1, "W48");
        Assert.True(row > 0);
        Assert.Contains("완료건", ws.Cell(row, 4).GetString());
        Assert.Equal("W49", ws.Cell(2, 1).GetString()); // 최신 주 먼저
    }

    [Fact] public void Range_ThisMonth_ExcludesOldDone()
    {
        using var wb = Export(ExportRange.ThisMonth);
        Assert.Equal(-1, FindRow(wb.Worksheet("완료"), 3, "완료건"));
        Assert.True(FindRow(wb.Worksheet("진행 중"), 3, "진행건") > 0);
    }

    [Theory]
    [InlineData(ExportRange.ThisMonth)]
    [InlineData(ExportRange.All)]
    public void Export_EmptyData_DoesNotThrow(ExportRange range)
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "empty.xlsx");
        new ExcelExporter(new FixedClock(Today)).Export(TodoData.CreateDefault(), range, path);
        using var wb = new XLWorkbook(path);
        Assert.Equal(5, wb.Worksheets.Count);
    }

    [Fact] public void DefaultFileName() =>
        Assert.Equal("업무현황_261202.xlsx", ExcelExporter.DefaultFileName(new DateOnly(2026, 12, 2)));
}
