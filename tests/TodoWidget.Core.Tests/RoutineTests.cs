namespace TodoWidget.Core.Tests;

public class RoutineTests
{
    // 2026-12-07 월, 12-08 화, 12-09 수, 12-14 월
    static DateOnly D(int day) => new(2026, 12, day);
    static readonly DayOfWeek[] Mon = { DayOfWeek.Monday };
    static readonly DayOfWeek[] Every = Enum.GetValues<DayOfWeek>();

    static (BoardEditor ed, TodoData data, FixedClock clock) Make(DateOnly today)
    {
        var data = TodoData.CreateDefault();
        var clock = new FixedClock(today);
        int n = 0;
        return (new BoardEditor(data, clock, () => "r" + (++n)), data, clock);
    }

    static RoutineEntry Single(TodoData data, DateOnly today) => Assert.Single(RoutineRules.Today(data, today));

    [Fact] public void Today_DueOnMonday_ShowsOnMondayOnly()
    {
        var (ed, data, _) = Make(D(1));
        ed.AddRoutine("메일 보고", Mon);
        var e = Single(data, D(7));
        Assert.Equal(D(7), e.DueDate);
        Assert.False(e.IsLate);
        Assert.True(Single(data, D(9)).IsLate); // 수요일엔 오늘 줄이 아니라 지연 줄
    }

    [Fact] public void Late_MissedMonday_ShowsUntilNextMonday()
    {
        var (ed, data, _) = Make(D(1));
        ed.AddRoutine("메일 보고", Mon);
        for (var d = 8; d <= 13; d++)
        {
            var e = Single(data, D(d));
            Assert.True(e.IsLate);
            Assert.Equal(D(7), e.DueDate);
            Assert.Equal("12/7 못 함", e.LateText);
        }
        var mon = Single(data, D(14));
        Assert.False(mon.IsLate);
        Assert.Equal(D(14), mon.DueDate);
        Assert.Equal("", mon.LateText);
    }

    [Fact] public void Late_Daily_NeverLate()
    {
        var (ed, data, _) = Make(D(1));
        ed.AddRoutine("서버 확인", Every);
        var e = Single(data, D(8));
        Assert.False(e.IsLate);
        Assert.Equal(D(8), e.DueDate);
    }

    [Fact] public void Late_CheckedToday_StaysDoneThenGone()
    {
        var (ed, data, clock) = Make(D(1));
        ed.AddRoutine("메일 보고", Mon);
        clock.Today = D(9);
        ed.ToggleRoutine(Single(data, D(9)));
        var e = Single(data, D(9));
        Assert.True(e.IsLate);
        Assert.True(e.IsDone);
        Assert.Empty(RoutineRules.Today(data, D(10)));
    }

    [Fact] public void Done_StaysTodayGoneNextDay()
    {
        var (ed, data, clock) = Make(D(1));
        ed.AddRoutine("메일 보고", Mon);
        clock.Today = D(7);
        ed.ToggleRoutine(Single(data, D(7)));
        Assert.True(Single(data, D(7)).IsDone);
        Assert.Empty(RoutineRules.Today(data, D(8)));
    }

    [Fact] public void NotLate_BeforeAdded()
    {
        var (ed, data, _) = Make(D(8));
        ed.AddRoutine("메일 보고", Mon);
        Assert.Empty(RoutineRules.Today(data, D(9)));
    }

    [Fact] public void Order_LateFirst()
    {
        var (ed, data, _) = Make(D(1));
        ed.AddRoutine("서버 확인", Every);
        ed.AddRoutine("메일 보고", Mon);
        var list = RoutineRules.Today(data, D(8));
        Assert.Equal(new[] { "메일 보고", "서버 확인" }, list.Select(e => e.Routine.Text));
        Assert.True(list[0].IsLate);
    }

    [Fact] public void HeaderText_CountsRemaining()
    {
        var (ed, data, clock) = Make(D(1));
        ed.AddRoutine("서버 확인", Every);
        ed.AddRoutine("메일 보고", Mon);
        clock.Today = D(7);
        Assert.Equal("오늘 루틴 · 2개 남음", RoutineRules.HeaderText(RoutineRules.Today(data, D(7))));
        ed.ToggleRoutine(RoutineRules.Today(data, D(7))[0]);
        var list = RoutineRules.Today(data, D(7));
        Assert.Equal("오늘 루틴 · 1개 남음", RoutineRules.HeaderText(list));
        Assert.Equal("루틴 · 1개 남음", RoutineRules.StripText(list));
        ed.ToggleRoutine(list[1]);
        Assert.Equal("오늘 루틴 · 다 했어요", RoutineRules.HeaderText(RoutineRules.Today(data, D(7))));
    }

    [Fact] public void DaysText_AllSeven_IsDaily()
    {
        Assert.Equal("매일", RoutineRules.DaysText(Every));
        Assert.Equal("매주 월 수 금", RoutineRules.DaysText(new[] { DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Wednesday }));
        Assert.Equal("매주 일", RoutineRules.DaysText(new[] { DayOfWeek.Sunday }));
    }

    [Fact] public void AddRoutine_BlankOrNoDays_ReturnsNull()
    {
        var (ed, data, _) = Make(D(1));
        Assert.Null(ed.AddRoutine("  ", Mon));
        Assert.Null(ed.AddRoutine("메일", Array.Empty<DayOfWeek>()));
        var r = ed.AddRoutine(" 메일 ", new[] { DayOfWeek.Monday, DayOfWeek.Monday });
        Assert.Equal("메일", r!.Text);
        Assert.Single(r.Days);
        Assert.Equal(D(1), r.AddedDate);
        Assert.Single(data.Routines);
    }

    [Fact] public void EditRoutine_ValidatesLikeAdd()
    {
        var (ed, _, _) = Make(D(1));
        var r = ed.AddRoutine("메일", Mon)!;
        Assert.False(ed.EditRoutine(r, "", Mon));
        Assert.False(ed.EditRoutine(r, "x", Array.Empty<DayOfWeek>()));
        Assert.True(ed.EditRoutine(r, "보고", Every));
        Assert.Equal("보고", r.Text);
        Assert.Equal(7, r.Days.Count);
    }

    [Fact] public void ToggleRoutine_UncheckRemovesCheck()
    {
        var (ed, data, clock) = Make(D(1));
        var r = ed.AddRoutine("메일", Mon)!;
        clock.Today = D(7);
        ed.ToggleRoutine(Single(data, D(7)));
        Assert.Equal(D(7), Assert.Single(r.Checks).DoneDate);
        ed.ToggleRoutine(Single(data, D(7)));
        Assert.Empty(r.Checks);
        Assert.False(Single(data, D(7)).IsDone);
    }

    [Fact] public void DeleteRoutine_ThenRestore_SamePosition()
    {
        var (ed, data, _) = Make(D(1));
        ed.AddRoutine("a", Mon);
        var b = ed.AddRoutine("b", Mon)!;
        ed.AddRoutine("c", Mon);
        var d = ed.DeleteRoutine(b);
        Assert.Equal(2, data.Routines.Count);
        ed.Restore(d);
        Assert.Same(b, data.Routines[1]);
    }
}
