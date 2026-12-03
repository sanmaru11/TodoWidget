using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

/// <summary>요일 버튼 하나(월~일).</summary>
public partial class DayPickViewModel : ObservableObject
{
    readonly Action _changed;
    public DayPickViewModel(DayOfWeek day, string label, Action changed) { Day = day; Label = label; _changed = changed; }
    public DayOfWeek Day { get; }
    public string Label { get; }
    [ObservableProperty] private bool isOn;
    partial void OnIsOnChanged(bool value) => _changed();
}

/// <summary>루틴 입력 칸(내용 + 요일). 추가와 고치기에 같이 쓴다.</summary>
public partial class RoutineFormViewModel : ObservableObject
{
    static readonly (DayOfWeek d, string l)[] Week =
    {
        (DayOfWeek.Monday, "월"), (DayOfWeek.Tuesday, "화"), (DayOfWeek.Wednesday, "수"), (DayOfWeek.Thursday, "목"),
        (DayOfWeek.Friday, "금"), (DayOfWeek.Saturday, "토"), (DayOfWeek.Sunday, "일")
    };

    readonly Func<string, List<DayOfWeek>, bool> _save;
    readonly Action _close;

    public RoutineFormViewModel(Func<string, List<DayOfWeek>, bool> save, Action close)
    {
        _save = save;
        _close = close;
        foreach (var (d, l) in Week) Days.Add(new DayPickViewModel(d, l, DaysChanged));
    }

    public ObservableCollection<DayPickViewModel> Days { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string text = "";

    List<DayOfWeek> Picked => Days.Where(x => x.IsOn).Select(x => x.Day).ToList();

    public string Summary => Picked.Count == 0 ? "요일을 골라 주세요 · 다 고르면 매일" : RoutineRules.DaysText(Picked) + " · 다 고르면 매일";

    void DaysChanged()
    {
        OnPropertyChanged(nameof(Summary));
        SaveCommand.NotifyCanExecuteChanged();
    }

    /// <summary>비우거나(추가) 기존 루틴 값으로 채운다(고치기).</summary>
    public void Load(string text, IEnumerable<DayOfWeek> days)
    {
        Text = text;
        var set = days.ToHashSet();
        foreach (var d in Days) d.IsOn = set.Contains(d.Day);
    }

    bool CanSave() => Text.Trim().Length > 0 && Days.Any(x => x.IsOn);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        if (_save(Text, Picked)) _close();
    }

    [RelayCommand] private void Cancel() => _close();
}

public partial class RoutineRowViewModel : ObservableObject
{
    public RoutineEntry Entry { get; }
    readonly RoutineCardViewModel _card;

    public RoutineRowViewModel(RoutineEntry entry, RoutineCardViewModel card, MainViewModel owner)
    {
        Entry = entry;
        _card = card;
        Form = new RoutineFormViewModel((t, d) => owner.EditRoutine(entry.Routine, t, d), () => IsEditing = false);
        DeleteCommand = new RelayCommand(() => owner.DeleteRoutine(entry.Routine));
    }

    public RoutineFormViewModel Form { get; }
    public IRelayCommand DeleteCommand { get; }
    [ObservableProperty] private bool isEditing;

    [RelayCommand]
    private void Edit()
    {
        Form.Load(Entry.Routine.Text, Entry.Routine.Days);
        IsEditing = true;
    }

    public string Text => Entry.Routine.Text;
    public string SubText => Entry.IsLate ? $"{Entry.DaysText} · {Entry.LateText}" : Entry.DaysText;
    public bool IsLate => Entry.IsLate;
    public bool IsDone => Entry.IsDone;
    public Brush TextBrush => BrushCache.Get(IsDone ? "#6E747D" : "#3D3550");

    [RelayCommand] private void Toggle() => _card.Toggle(Entry);
}

/// <summary>페이지 위 "오늘 루틴" 카드(스펙 5.9). 탭을 넘겨도 그대로다.</summary>
public partial class RoutineCardViewModel : ObservableObject
{
    readonly MainViewModel _owner;
    DateOnly _day;

    public RoutineCardViewModel(MainViewModel owner)
    {
        _owner = owner;
        _day = owner.Clock.Today;
        AddForm = new RoutineFormViewModel(owner.AddRoutine, () => AddOpen = false);
        Refresh();
    }

    public ObservableCollection<RoutineRowViewModel> Rows { get; } = new();
    public RoutineFormViewModel AddForm { get; }

    [ObservableProperty] private string headerText = "";
    [ObservableProperty] private string stripText = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCard), nameof(ShowStrip))]
    private bool hasRows;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowCard), nameof(ShowStrip))]
    private bool isCollapsed;

    [ObservableProperty] private bool addOpen;

    public bool ShowCard => HasRows && !IsCollapsed;
    public bool ShowStrip => HasRows && IsCollapsed;

    /// <summary>오늘 기준으로 줄을 다시 만든다. 날짜가 바뀌면 다시 펼친다.</summary>
    public void Refresh()
    {
        var today = _owner.Clock.Today;
        if (today != _day) { _day = today; IsCollapsed = false; }
        var entries = RoutineRules.Today(_owner.Data, today);
        Rows.Clear();
        foreach (var e in entries) Rows.Add(new RoutineRowViewModel(e, this, _owner));
        HasRows = Rows.Count > 0;
        HeaderText = RoutineRules.HeaderText(entries);
        StripText = RoutineRules.StripText(entries);
    }

    public void Toggle(RoutineEntry e)
    {
        _owner.Editor.ToggleRoutine(e);
        _owner.RoutinesChanged();
    }

    [RelayCommand] private void Collapse() => IsCollapsed = true;
    [RelayCommand] private void Expand() => IsCollapsed = false;

    [RelayCommand]
    private void OpenAdd()
    {
        AddForm.Load("", Array.Empty<DayOfWeek>());
        AddOpen = true;
    }
}
