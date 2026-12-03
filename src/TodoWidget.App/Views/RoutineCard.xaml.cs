using System.Windows;
using System.Windows.Controls;

namespace TodoWidget.App.Views;

public partial class RoutineCard : UserControl
{
    public RoutineCard() { InitializeComponent(); }

    // 입력 칸이 펼쳐지면 바로 쓸 수 있게 포커스
    void FocusWhenVisible(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
            box.Dispatcher.BeginInvoke(new Action(() => { box.Focus(); box.SelectAll(); }));
    }
}
