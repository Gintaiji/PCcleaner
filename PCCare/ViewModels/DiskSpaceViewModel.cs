using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Forms;
using PCCare.Helpers;
using PCCare.Models;
using PCCare.Services;

namespace PCCare.ViewModels;

public class DiskSpaceViewModel : ObservableObject
{
    private readonly IDiskSpaceService _diskSpaceService;
    private readonly ILogService _logService;
    private string _selectedFolder = string.Empty;
    private bool _isScanning;
    private string _status = "Sélectionnez un dossier puis lancez l'analyse.";

    public ObservableCollection<FileItem> LargestFiles { get; } = new();

    public string SelectedFolder
    {
        get => _selectedFolder;
        set => SetProperty(ref _selectedFolder, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (SetProperty(ref _isScanning, value))
            {
                ScanCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public RelayCommand BrowseCommand { get; }
    public AsyncRelayCommand ScanCommand { get; }

    public DiskSpaceViewModel(IDiskSpaceService diskSpaceService, ILogService logService)
    {
        _diskSpaceService = diskSpaceService;
        _logService = logService;

        BrowseCommand = new RelayCommand(_ => BrowseFolder());
        ScanCommand = new AsyncRelayCommand(_ => ScanAsync(), _ => !IsScanning && Directory.Exists(SelectedFolder));
    }

    private void BrowseFolder()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Sélectionnez un dossier à analyser"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            SelectedFolder = dialog.SelectedPath;
            ScanCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task ScanAsync()
    {
        try
        {
            IsScanning = true;
            LargestFiles.Clear();
            Status = "Analyse en cours...";

            await _logService.LogAsync($"Analyse espace disque démarrée: {SelectedFolder}");
            var files = await _diskSpaceService.GetLargestFilesAsync(SelectedFolder, 50);
            foreach (var file in files)
            {
                LargestFiles.Add(file);
            }

            Status = $"Terminé. {LargestFiles.Count} fichier(s) affiché(s).";
            await _logService.LogAsync($"Analyse espace disque terminée: {LargestFiles.Count} fichiers.");
        }
        catch (Exception ex)
        {
            Status = $"Erreur: {ex.Message}";
            await _logService.LogAsync($"Erreur analyse espace disque: {ex}");
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsScanning = false;
        }
    }
}
