namespace TodoWidget.Core.Tests;

public class DateTextTests
{
    [Fact] public void Short_SameYear() =>
        Assert.Equal("12/1", DateText.Short(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2)));

    [Fact] public void Format_OtherYear() =>
        Assert.Equal("25/12/31", DateText.Short(new DateOnly(2025, 12, 31), new DateOnly(2026, 1, 2)));

    [Fact] public void ItemDates_Open()
    {
        var i = new Item { AddedDate = new DateOnly(2026, 12, 1) };
        Assert.Equal("12/1 추가", DateText.ItemDates(i, new DateOnly(2026, 12, 2)));
    }

    [Fact] public void ItemDates_Done()
    {
        var i = new Item { AddedDate = new DateOnly(2026, 11, 24), DoneDate = new DateOnly(2026, 11, 28) };
        Assert.Equal("11/24 추가, 11/28 완료", DateText.ItemDates(i, new DateOnly(2026, 12, 2)));
    }

    [Theory]
    [InlineData(2026, 12, 2, 49, 2026)]
    [InlineData(2026, 12, 31, 53, 2026)]
    [InlineData(2027, 1, 1, 53, 2026)]
    [InlineData(2027, 1, 4, 1, 2027)]
    public void IsoWeek_YearBoundary(int y, int m, int d, int week, int wy)
    {
        var dt = new DateOnly(y, m, d);
        Assert.Equal(week, DateText.IsoWeek(dt));
        Assert.Equal(wy, DateText.IsoWeekYear(dt));
    }

    [Fact] public void WeekLabel() =>
        Assert.Equal("W49", DateText.WeekLabel(new DateOnly(2026, 12, 2)));
}
