using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TodoWidget.App.ViewModels;

public partial class CategoryViewModel : ObservableObject
{
    readonly TabViewModel _tab;

    public CategoryViewModel(string name, TabViewModel tab) { Name = name; _tab = tab; }

    /// <summary>"" = 분류 없음(제목을 보이지 않는다)</summary>
    public string Name { get; }
    public bool ShowTitle => Name.Length > 0;
    public ObservableCollection<ItemViewModel> Items { get; } = new();

    [ObservableProperty] private bool isEmpty;

    public void Update(bool isEmpty, IReadOnlyList<ItemViewModel> items)
    {
        IsEmpty = isEmpty;
        CollectionSync.Apply(Items, items);
    }

    // ---- 이름 바꾸기 ----
    [ObservableProperty] private bool isRenaming;
    [ObservableProperty] private string renameText = "";

    [RelayCommand]
    private void BeginRename()
    {
        RenameText = Name;
        IsRenaming = true;
    }

    [RelayCommand]
    private void CommitRename()
    {
        if (!IsRenaming) return;
        IsRenaming = false;
        // 빈 이름·중복 이름이면 BoardEditor가 false를 주고 그대로 둔다
        if (_tab.Owner.Editor.RenameCategory(_tab.Model, Name, RenameText)) _tab.Owner.Changed(_tab);
    }

    [RelayCommand] private void CancelRename() => IsRenaming = false;

    // ---- 순서 ----
    [RelayCommand] private void MoveUp() => Move(-1);
    [RelayCommand] private void MoveDown() => Move(1);

    void Move(int delta)
    {
        _tab.Owner.Editor.MoveCategory(_tab.Model, Name, delta);
        _tab.Owner.Changed(_tab);
    }

    // ---- 삭제 ----
    [ObservableProperty] private bool isConfirmingDelete;

    [RelayCommand]
    private void Delete()
    {
        // 지난 완료 항목도 이 분류에 속하므로 모델 전체로 센다
        if (_tab.Model.Items.Any(i => i.Category == Name)) IsConfirmingDelete = true;
        else Remove(deleteItems: false);
    }

    [RelayCommand] private void MoveItemsToNone() => Remove(deleteItems: false);
    [RelayCommand] private void DeleteWithItems() => Remove(deleteItems: true);
    [RelayCommand] private void CancelDelete() => IsConfirmingDelete = false;

    void Remove(bool deleteItems)
    {
        IsConfirmingDelete = false;
        _tab.Owner.Editor.DeleteCategory(_tab.Model, Name, deleteItems);
        _tab.Owner.Changed(_tab);
    }
}

public partial class ArchiveGroupViewModel : ObservableObject
{
    public ArchiveGroupViewModel(string dateLabel) { DateLabel = dateLabel; }

    [ObservableProperty] private string dateLabel;
    public ObservableCollection<ItemViewModel> Items { get; } = new();
}
