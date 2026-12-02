using System.Windows;
using System.Windows.Controls;
using TodoWidget.App.ViewModels;

namespace TodoWidget.App.Views;

public partial class ItemRow : UserControl
{
    public ItemRow() { InitializeComponent(); }

    // 입력 칸이 나타나면 바로 쓸 수 있게 포커스(고치기는 내용 전체 선택)
    void FocusWhenVisible(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
            box.Dispatcher.BeginInvoke(new Action(() => { box.Focus(); box.SelectAll(); }));
    }

    void CommitOnLostFocus(object sender, RoutedEventArgs e) =>
        (DataContext as ItemViewModel)?.CommitEditCommand.Execute(null);
}
