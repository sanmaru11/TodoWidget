using System.Windows.Controls.Primitives;
using System.Windows.Input;
using TodoWidget.App.ViewModels;

namespace TodoWidget.App.Views;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }

    void Grip_DragDelta(object sender, DragDeltaEventArgs e) =>
        Height = Math.Clamp(Height + e.VerticalChange, MinHeight, MaxHeight);

    // Alt+F4로 닫혀도 트레이에서 다시 열 수 있게 숨기기만 한다
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!App.IsExiting)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }
}
