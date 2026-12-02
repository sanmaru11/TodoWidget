using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using TodoWidget.App.ViewModels;

namespace TodoWidget.App.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() { InitializeComponent(); }

    void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) Window.GetWindow(this)?.DragMove();
    }

    // 저장 위치를 묻고 내보낸다. 창이 항상 위라서 대화상자 주인을 지정해 뒤로 숨지 않게 한다.
    void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm) return;
        var dialog = new SaveFileDialog
        {
            Title = "엑셀로 내보내기",
            FileName = vm.SuggestedFileName,
            DefaultExt = ".xlsx",
            Filter = "Excel 통합 문서 (*.xlsx)|*.xlsx",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) vm.ExportTo(dialog.FileName);
    }
}
