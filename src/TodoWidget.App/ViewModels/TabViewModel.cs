using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

public partial class TabViewModel : ObservableObject
{
    public Tab Model { get; }
    public MainViewModel Owner { get; }

    readonly Dictionary<Item, ItemViewModel> _items = new();
    readonly Dictionary<string, CategoryViewModel> _groups = new();
    readonly Dictionary<DateOnly, ArchiveGroupViewModel> _archiveGroups = new();

    public TabViewModel(Tab model, MainViewModel owner)
    {
        Model = model;
        Owner = owner;
        AddForm = new AddFormViewModel(this);
        Refresh();
    }

    public AddFormViewModel AddForm { get; }
    public ObservableCollection<CategoryViewModel> Groups { get; } = new();
    public ObservableCollection<ArchiveGroupViewModel> Archive { get; } = new();

    // ---- 화면 값 ----
    public string Name => Model.Name;
    public Brush BgBrush => BrushCache.Get(Palette.Get(Model.ColorKey).Bg);
    public Brush MidBrush => BrushCache.Get(Palette.Get(Model.ColorKey).Mid);
    public Brush InkBrush => BrushCache.Get(Palette.Get(Model.ColorKey).Ink);
    public bool HasOpenRequest => BoardRules.HasOpenRequest(Model);
    public string ProgressText => BoardRules.ProgressText(Model);
    public int ArchiveCount { get; private set; }
    public bool HasArchive => ArchiveCount > 0;
    public string ArchiveToggleText => ShowArchive ? "지난 완료 숨기기" : $"지난 완료 {ArchiveCount}개 보기";

    /// <summary>데이터에 항목이 하나도 없으면 첫 할 일을 적어 보라고 안내한다.</summary>
    public bool ShowEmptyHint => Owner.Data.Tabs.All(t => t.Items.Count == 0);
    public void RefreshHint() => OnPropertyChanged(nameof(ShowEmptyHint));

    [ObservableProperty] private bool isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ArchiveToggleText))]
    private bool showArchive;

    // ---- 분류만 먼저 추가 ----
    [ObservableProperty] private bool isAddingCategory;
    [ObservableProperty] private string categoryDraft = "";

    [RelayCommand] private void StartAddCategory() { CategoryDraft = ""; IsAddingCategory = true; }
    [RelayCommand] private void CancelAddCategory() => IsAddingCategory = false;

    [RelayCommand]
    private void ConfirmAddCategory()
    {
        if (Owner.Editor.AddCategory(Model, CategoryDraft)) Owner.Changed(this);
        IsAddingCategory = false; // 빈 이름·중복이면 아무것도 만들지 않고 닫는다
    }

    [RelayCommand] private void ToggleArchive() => ShowArchive = !ShowArchive;
    [RelayCommand] private void Prev() => Owner.PrevTabCommand.Execute(null);
    [RelayCommand] private void Next() => Owner.NextTabCommand.Execute(null);

    // ---- 다시 계산 ----
    ItemViewModel Vm(Item item, bool inArchive)
    {
        if (!_items.TryGetValue(item, out var vm)) _items[item] = vm = new ItemViewModel(item, this);
        vm.InArchive = inArchive;
        return vm;
    }

    /// <summary>오늘 날짜 기준으로 목록·지난 완료·진행 문구를 다시 만든다.</summary>
    public void Refresh()
    {
        var today = Owner.Clock.Today;
        var visible = BoardRules.VisibleGroups(Model, today);
        var archive = BoardRules.Archive(Model, today);

        var live = new HashSet<Item>(Model.Items);
        foreach (var gone in _items.Keys.Where(k => !live.Contains(k)).ToList()) _items.Remove(gone);

        var groups = new List<CategoryViewModel>();
        foreach (var g in visible)
        {
            if (!_groups.TryGetValue(g.Name, out var cvm)) _groups[g.Name] = cvm = new CategoryViewModel(g.Name, this);
            cvm.Update(g.IsEmpty, g.Items.Select(i => Vm(i, false)).ToList());
            groups.Add(cvm);
        }
        CollectionSync.Apply(Groups, groups);
        // 이름이 바뀌거나 지워진 분류의 낡은 뷰모델은 버린다
        foreach (var stale in _groups.Keys.Where(k => visible.All(g => g.Name != k)).ToList()) _groups.Remove(stale);

        var archiveGroups = new List<ArchiveGroupViewModel>();
        foreach (var a in archive)
        {
            if (!_archiveGroups.TryGetValue(a.DoneDate, out var avm)) _archiveGroups[a.DoneDate] = avm = new ArchiveGroupViewModel("");
            avm.DateLabel = DateText.Short(a.DoneDate, today) + " 완료";
            CollectionSync.Apply(avm.Items, a.Items.Select(i => Vm(i, true)).ToList());
            archiveGroups.Add(avm);
        }
        CollectionSync.Apply(Archive, archiveGroups);

        ArchiveCount = archive.Sum(a => a.Items.Count);
        if (ArchiveCount == 0) ShowArchive = false;

        foreach (var vm in _items.Values) vm.Update();
        AddForm.RefreshOptions();
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(BgBrush));
        OnPropertyChanged(nameof(MidBrush));
        OnPropertyChanged(nameof(InkBrush));
        OnPropertyChanged(nameof(HasOpenRequest));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ArchiveCount));
        OnPropertyChanged(nameof(HasArchive));
        OnPropertyChanged(nameof(ArchiveToggleText));
    }
}
