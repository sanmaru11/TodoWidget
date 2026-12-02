using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace TodoWidget.App.Views;

public class InverseBoolToVisibility : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) =>
        throw new NotSupportedException();
}

public partial class PageView : UserControl
{
    public PageView() { InitializeComponent(); }

    void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) Window.GetWindow(this)?.DragMove();
    }

    void CategoryButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var menu = button.ContextMenu!;
        menu.PlacementTarget = button;
        menu.Placement = PlacementMode.Top;
        menu.IsOpen = true;
    }

    // 이름 바꾸기 칸이 열리면 바로 입력하게 하고, 포커스를 잃으면 저장
    void FocusWhenVisible(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && sender is TextBox box)
            box.Dispatcher.BeginInvoke(new Action(() => { box.Focus(); box.SelectAll(); }));
    }

    void CommitRenameOnLostFocus(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is TodoWidget.App.ViewModels.CategoryViewModel c) c.CommitRenameCommand.Execute(null);
    }

    // 분류 이름 칸이 열리면 바로 입력할 수 있게 포커스를 준다
    void CategoryDraftBox_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true) ((TextBox)sender).Dispatcher.BeginInvoke(new Action(() => ((TextBox)sender).Focus()));
    }
}
