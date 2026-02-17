using PCCare.Helpers;
using PCCare.Services;

namespace PCCare.ViewModels;

public class MainViewModel : ObservableObject
{
    private readonly ILogService _logService;
    private string _logsText = string.Empty;

    public RelayCommand RunSfcCommand { get; }
    public RelayCommand RunDismCommand { get; }
    public RelayCommand RunChkdskCommand { get; }

    public string LogsText
    {
        get => _logsText;
        private set => SetProperty(ref _logsText, value);
    }

    public string LogFilePath => _logService.LogFilePath;

    public MainViewModel()
    {
        _logService = new FileLogService();
        _logService.LogAdded += OnLogAdded;

        RunSfcCommand = new RelayCommand(_ => _ = LogTodoAsync("SFC"));
        RunDismCommand = new RelayCommand(_ => _ = LogTodoAsync("DISM"));
        RunChkdskCommand = new RelayCommand(_ => _ = LogTodoAsync("CHKDSK"));

        _ = _logService.LogAsync("Application démarrée. Itération UI/MVVM minimale active.");
    }

    private void OnLogAdded(string line)
    {
        LogsText += line + Environment.NewLine;
    }

    private async Task LogTodoAsync(string action)
    {
        await _logService.LogAsync($"TODO: exécution de {action} non implémentée dans cette itération.");
    }
}
