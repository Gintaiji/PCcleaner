using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using PCCare.Helpers;
using PCCare.Models;
using PCCare.Services;

namespace PCCare.ViewModels;

public class HealthViewModel : ObservableObject
{
    private readonly IHealthCommandService _healthCommandService;
    private readonly IAdminService _adminService;
    private readonly ILogService _logService;
    private string _liveOutput = string.Empty;
    private bool _isRunning;

    public ObservableCollection<HealthCommandDefinition> Commands { get; } = new();

    public string LiveOutput
    {
        get => _liveOutput;
        set => SetProperty(ref _liveOutput, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (SetProperty(ref _isRunning, value))
            {
                foreach (var cmd in RunCommandHandlers.Values)
                {
                    cmd.RaiseCanExecuteChanged();
                }
            }
        }
    }

    public Dictionary<string, AsyncRelayCommand> RunCommandHandlers { get; } = new();

    public RelayCommand RelaunchAdminCommand { get; }

    public bool IsAdministrator => _adminService.IsAdministrator();

    public HealthViewModel(IHealthCommandService healthCommandService, IAdminService adminService, ILogService logService)
    {
        _healthCommandService = healthCommandService;
        _adminService = adminService;
        _logService = logService;

        foreach (var command in _healthCommandService.Commands)
        {
            Commands.Add(command);
            RunCommandHandlers[command.Name] = new AsyncRelayCommand(_ => RunCommandAsync(command), _ => !IsRunning);
        }

        RelaunchAdminCommand = new RelayCommand(_ => RelaunchAsAdmin());
    }

    private async Task RunCommandAsync(HealthCommandDefinition command)
    {
        var builder = new StringBuilder();
        try
        {
            if (command.RequiresAdmin && !_adminService.IsAdministrator())
            {
                MessageBox.Show("Cette commande nécessite les droits administrateur. Utilisez le bouton de relance en admin.", "Élévation requise", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsRunning = true;
            LiveOutput = $">>> {command.Name}{Environment.NewLine}";
            await _logService.LogAsync($"Démarrage commande santé: {command.Name}");

            var exitCode = await _healthCommandService.RunCommandAsync(command, output =>
            {
                var line = $"[{output.Timestamp:HH:mm:ss}] ({output.Source}) {output.Message}";
                builder.AppendLine(line);

                Application.Current.Dispatcher.Invoke(() =>
                {
                    LiveOutput += line + Environment.NewLine;
                });
            });

            await _logService.LogAsync($"Fin commande santé: {command.Name} - ExitCode={exitCode}");
            LiveOutput += $"{Environment.NewLine}>>> Terminé avec code {exitCode}.{Environment.NewLine}";
        }
        catch (Exception ex)
        {
            await _logService.LogAsync($"Erreur commande santé {command.Name}: {ex}");
            LiveOutput += $"{Environment.NewLine}[ERREUR] {ex.Message}{Environment.NewLine}";
        }
        finally
        {
            IsRunning = false;
        }
    }

    private void RelaunchAsAdmin()
    {
        if (_adminService.IsAdministrator())
        {
            MessageBox.Show("L'application est déjà en mode administrateur.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (_adminService.RelaunchAsAdministrator())
        {
            Application.Current.Shutdown();
        }
        else
        {
            MessageBox.Show("Impossible de relancer l'application en administrateur.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
