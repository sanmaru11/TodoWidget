using System.Windows.Controls;
using System.Windows.Input;
using TodoWidget.App.ViewModels;

namespace TodoWidget.App.Views;

public partial class TabStrip : UserControl
{
    public TabStrip() { InitializeComponent(); }

    // 탭 줄 위에서 휠을 굴리면 이전/다음 탭
    void TabStrip_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (DataContext is not MainViewModel vm || e.Delta == 0) return;
        (e.Delta > 0 ? vm.PrevTabCommand : vm.NextTabCommand).Execute(null);
        e.Handled = true;
    }
}
