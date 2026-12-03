using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoWidget.Core;

namespace TodoWidget.App.ViewModels;

public class NoteViewModel
{
    public NoteViewModel(string date, string text, Brush dateBrush) { Date = date; Text = text; DateBrush = dateBrush; }
    public string Date { get; }
    public string Text { get; }
    public Brush DateBrush { get; }
}

public partial class ItemViewModel : ObservableObject
{
    public Item Model { get; }
    public TabViewModel Tab { get; }

    public ItemViewModel(Item model, TabViewModel tab) { Model = model; Tab = tab; }

    /// <summary>지난 완료 목록에 있으면 분류까지 함께 보여준다.</summary>
    public bool InArchive { get; set; }

    public string Text => Model.Text;
    public bool IsDone => Model.DoneDate != null;
    public bool IsLater => Model.IsLater;
    public bool HasKind => Model.Kind != ItemKind.Normal;
    public string KindText => Model.Kind switch { ItemKind.Request => "요청", ItemKind.Issue => "이슈", _ => "" };
    public Brush KindBrush => BrushCache.Get(Model.Kind == ItemKind.Request ? "#B24A17" : "#B3261E");
    public Brush MidBrush => Tab.MidBrush;
    public Brush TextBrush => BrushCache.Get(IsDone || IsLater ? "#6E747D" : "#3D3550");

    public string DatesLine
    {
        get
        {
            var dates = DateText.ItemDates(Model, Tab.Owner.Clock.Today);
            if (!InArchive) return dates;
            var parts = new List<string>();
            if (Model.Category.Length > 0) parts.Add(Model.Category);
            parts.Add(dates);
            if (HasKind) parts.Add(KindText);
            return string.Join(", ", parts);
        }
    }

    // ---- 메뉴 문구 ----
    public string LaterMenuText => IsLater ? "지금 할 일로" : "나중에로";
    public string KindMenuText => "종류: " + (HasKind ? KindText : "일반") + " → " + Model.Kind switch
    {
        ItemKind.Normal => "요청",
        ItemKind.Request => "이슈",
        _ => "일반"
    };

    // ---- 메모 ----
    public ObservableCollection<NoteViewModel> Notes { get; } = new();
    public bool HasNotes => Model.Notes.Count > 0;
    public string NoteCountText => HasNotes ? Model.Notes.Count.ToString() : "";
    public Brush NoteBrush => HasNotes ? Tab.InkBrush : BrushCache.Get("#6E747D");

    [ObservableProperty] private bool notesOpen;
    [ObservableProperty] private string noteDraft = "";

    // ---- 고치기 ----
    [ObservableProperty] private bool isEditing;
    [ObservableProperty] private string editText = "";

    /// <summary>모델이 바뀐 뒤 화면 값을 다시 읽게 한다.</summary>
    public void Update()
    {
        SyncNotes();
        OnPropertyChanged(string.Empty);
    }

    void SyncNotes()
    {
        if (Notes.Count == Model.Notes.Count) return;
        Notes.Clear();
        var today = Tab.Owner.Clock.Today;
        foreach (var n in Model.Notes) Notes.Add(new NoteViewModel(DateText.Short(n.Date, today), n.Text, Tab.InkBrush));
    }

    [RelayCommand]
    private void ToggleDone()
    {
        Tab.Owner.Editor.ToggleDone(Model);
        Tab.Owner.Changed(Tab);
    }

    [RelayCommand]
    private void BeginEdit()
    {
        EditText = Model.Text;
        IsEditing = true;
    }

    // 포커스를 잃어도 저장한다. Enter/Esc 뒤에 따라오는 포커스 이동은 IsEditing으로 걸러낸다.
    [RelayCommand]
    private void CommitEdit()
    {
        if (!IsEditing) return;
        IsEditing = false;
        Tab.Owner.Editor.EditText(Model, EditText);
        Tab.Owner.Changed(Tab);
    }

    [RelayCommand] private void CancelEdit() => IsEditing = false;

    [RelayCommand] private void ToggleNotes() => NotesOpen = !NotesOpen;
    [RelayCommand] private void OpenNotes() => NotesOpen = true;

    [RelayCommand]
    private void AddNote()
    {
        if (Tab.Owner.Editor.AddNote(Model, NoteDraft) == null) return;
        NoteDraft = "";
        Tab.Owner.Changed(Tab);
    }

    [RelayCommand]
    private void ToggleLater()
    {
        Tab.Owner.Editor.ToggleLater(Model);
        Tab.Owner.Changed(Tab);
    }

    [RelayCommand]
    private void CycleKind()
    {
        Tab.Owner.Editor.CycleKind(Model);
        Tab.Owner.Changed(Tab);
    }

    [RelayCommand]
    private void Delete()
    {
        var deleted = Tab.Owner.Editor.DeleteItem(Tab.Model, Model);
        Tab.Owner.Undo.Show(Model.Text, () =>
        {
            Tab.Owner.Editor.Restore(deleted);
            var tab = Tab.Owner.Tabs.FirstOrDefault(t => t.Model == deleted.Tab);
            if (tab != null) Tab.Owner.Changed(tab);
        });
        Tab.Owner.Changed(Tab);
    }
}
