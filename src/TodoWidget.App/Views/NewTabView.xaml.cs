using System.Windows;
using System.Windows.Controls;

namespace TodoWidget.App.Views;

public partial class NewTabView : UserControl
{
    public NewTabView() { InitializeComponent(); }

    // 화면이 열리면 바로 이름을 쓸 수 있게 포커스
    void FocusWhenVisible(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
            box.Dispatcher.BeginInvoke(new Action(() => box.Focus()));
    }
}
