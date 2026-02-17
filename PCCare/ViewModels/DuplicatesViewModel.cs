using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Forms;
using PCCare.Helpers;
using PCCare.Models;
using PCCare.Services;

namespace PCCare.ViewModels;

public class DuplicatesViewModel : ObservableObject
{
    private readonly IDuplicateFinderService _duplicateFinderService;
    private readonly IDeletionService _deletionService;
    private readonly ILogService _logService;

    private string _selectedFolder = string.Empty;
    private string _quarantineFolder = string.Empty;
    private bool _isScanning;
    private string _status = "Sélectionnez un dossier puis lancez le scan des doublons.";
    private bool _simulationMode = true;
    private bool _useRecycleBin = true;

    public ObservableCollection<DuplicateGroup> DuplicateGroups { get; } = new();

    public string SelectedFolder
    {
        get => _selectedFolder;
        set => SetProperty(ref _selectedFolder, value);
    }

    public string QuarantineFolder
    {
        get => _quarantineFolder;
        set => SetProperty(ref _quarantineFolder, value);
    }

    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (SetProperty(ref _isScanning, value))
            {
                ScanCommand.RaiseCanExecuteChanged();
                RemoveSelectedCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public bool SimulationMode
    {
        get => _simulationMode;
        set => SetProperty(ref _simulationMode, value);
    }

    public bool UseRecycleBin
    {
        get => _useRecycleBin;
        set => SetProperty(ref _useRecycleBin, value);
    }

    public long EstimatedGainBytes => DuplicateGroups
        .SelectMany(g => g.Files)
        .Where(f => f.IsSelected)
        .Sum(f => f.SizeBytes);

    public RelayCommand BrowseScanFolderCommand { get; }
    public RelayCommand BrowseQuarantineFolderCommand { get; }
    public AsyncRelayCommand ScanCommand { get; }
    public AsyncRelayCommand RemoveSelectedCommand { get; }

    public DuplicatesViewModel(IDuplicateFinderService duplicateFinderService, IDeletionService deletionService, ILogService logService)
    {
        _duplicateFinderService = duplicateFinderService;
        _deletionService = deletionService;
        _logService = logService;

        BrowseScanFolderCommand = new RelayCommand(_ => BrowseScanFolder());
        BrowseQuarantineFolderCommand = new RelayCommand(_ => BrowseQuarantineFolder());
        ScanCommand = new AsyncRelayCommand(_ => ScanAsync(), _ => !IsScanning && Directory.Exists(SelectedFolder));
        RemoveSelectedCommand = new AsyncRelayCommand(_ => RemoveSelectedAsync(), _ => !IsScanning);
    }

    private void BrowseScanFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Dossier à scanner pour les doublons" };
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            SelectedFolder = dialog.SelectedPath;
            ScanCommand.RaiseCanExecuteChanged();
        }
    }

    private void BrowseQuarantineFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Dossier de quarantaine" };
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            QuarantineFolder = dialog.SelectedPath;
        }
    }

    private async Task ScanAsync()
    {
        try
        {
            IsScanning = true;
            DuplicateGroups.Clear();
            Status = "Scan en cours...";

            await _logService.LogAsync($"Scan doublons démarré: {SelectedFolder}");

            var groups = await _duplicateFinderService.FindDuplicatesAsync(SelectedFolder, progress =>
            {
                Application.Current.Dispatcher.Invoke(() => Status = progress);
            });

            foreach (var group in groups)
            {
                DuplicateGroups.Add(group);
                foreach (var file in group.Files)
                {
                    file.PropertyChanged += (_, args) =>
                    {
                        if (args.PropertyName == nameof(DuplicateFileItem.IsSelected))
                        {
                            OnPropertyChanged(nameof(EstimatedGainBytes));
                        }
                    };
                }
            }

            OnPropertyChanged(nameof(EstimatedGainBytes));
            Status = $"Scan terminé. Groupes de doublons: {DuplicateGroups.Count}";
            await _logService.LogAsync($"Scan doublons terminé: {DuplicateGroups.Count} groupes.");
        }
        catch (Exception ex)
        {
            Status = $"Erreur: {ex.Message}";
            await _logService.LogAsync($"Erreur scan doublons: {ex}");
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private async Task RemoveSelectedAsync()
    {
        var selected = DuplicateGroups.SelectMany(g => g.Files).Where(f => f.IsSelected).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show("Sélectionnez au moins un fichier.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var mode = SimulationMode ? "SIMULATION" : (UseRecycleBin ? "Corbeille" : $"Quarantaine ({QuarantineFolder})");
        var riskMessage =
            "⚠️ Risque: vous allez déplacer/supprimer les fichiers sélectionnés.\n\n" +
            $"Mode actuel: {mode}\n" +
            $"Fichiers sélectionnés: {selected.Count}\n" +
            $"Gain estimé: {FormatBytes(EstimatedGainBytes)}\n\n" +
            "Confirmez-vous l'opération ?";

        var confirm = MessageBox.Show(riskMessage, "Confirmation requise", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        if (!SimulationMode && !UseRecycleBin && string.IsNullOrWhiteSpace(QuarantineFolder))
        {
            MessageBox.Show("Choisissez un dossier de quarantaine ou activez l'option Corbeille.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            IsScanning = true;
            foreach (var file in selected)
            {
                var result = await _deletionService.DeleteAsync(file.FullPath, SimulationMode, UseRecycleBin, QuarantineFolder);
                await _logService.LogAsync(result);
            }

            Status = $"Traitement terminé. Éléments traités: {selected.Count}";
            MessageBox.Show("Opération terminée. Consultez le log pour les détails.", "Terminé", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Status = $"Erreur: {ex.Message}";
            await _logService.LogAsync($"Erreur suppression/quarantaine: {ex}");
            MessageBox.Show(ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsScanning = false;
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }
}
