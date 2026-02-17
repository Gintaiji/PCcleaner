using System.Windows;
using PCCare.ViewModels;

namespace PCCare;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }

    private void LogsTextBox_OnTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        LogsTextBox.ScrollToEnd();
    }
}
