using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

public record CategoryOption(string Value, string Label, bool IsNew);

public partial class AddFormViewModel : ObservableObject
{
    static readonly CategoryOption None = new("", "분류 없음", false);
    static readonly CategoryOption New = new("", "＋ 새 분류", true);

    readonly TabViewModel _tab;

    public AddFormViewModel(TabViewModel tab)
    {
        _tab = tab;
        selected = None;
        RefreshOptions();
    }

    public ObservableCollection<CategoryOption> Options { get; } = new();

    [ObservableProperty] private string text = "";
    [ObservableProperty] private string newCategoryName = "";
    [ObservableProperty] private bool isLater;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CategoryLabel), nameof(IsNewCategory))]
    private CategoryOption selected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KindLabel))]
    private ItemKind kind;

    public bool IsNewCategory => Selected.IsNew;
    public string CategoryLabel => Selected.Label;
    public string KindLabel => Kind switch { ItemKind.Request => "요청", ItemKind.Issue => "이슈", _ => "일반" };

    /// <summary>분류가 늘거나 줄었을 때 선택지를 다시 만든다. 선택은 가능하면 유지.</summary>
    public void RefreshOptions()
    {
        var all = new List<CategoryOption> { None };
        all.AddRange(_tab.Model.Categories.Select(c => new CategoryOption(c, c, false)));
        all.Add(New);
        CollectionSync.Apply(Options, all);
        if (!Options.Contains(Selected)) Selected = None;
    }

    [RelayCommand] private void PickCategory(CategoryOption option) => Selected = option;

    [RelayCommand]
    private void CycleKind() =>
        Kind = Kind switch { ItemKind.Normal => ItemKind.Request, ItemKind.Request => ItemKind.Issue, _ => ItemKind.Normal };

    [RelayCommand]
    private void Add()
    {
        string category;
        if (Selected.IsNew)
        {
            category = NewCategoryName.Trim();
            if (category.Length == 0) return; // 새 분류 이름이 비었으면 추가하지 않는다
        }
        else category = Selected.Value;

        var item = _tab.Owner.Editor.AddItem(_tab.Model, Text, category, Kind, IsLater);
        if (item == null) return;

        Text = "";
        NewCategoryName = "";
        // 한 번 고른 값이 다음 항목에 몰래 따라가지 않게 되돌린다
        Kind = ItemKind.Normal;
        IsLater = false;
        _tab.Owner.Changed(_tab);
        Selected = Options.FirstOrDefault(o => !o.IsNew && o.Value == category) ?? None;
    }
}
