# PC Care (WPF .NET) — itération UI minimale

Cette itération met en place une base propre pour la suite:
- UI WPF avec 3 onglets: **Santé Windows**, **Espace disque**, **Doublons**.
- Panneau **Logs** commun en bas (read-only, auto-scroll).
- Architecture **MVVM** avec `MainViewModel` + commandes `ICommand`.
- `LogService` thread-safe avec écriture fichier horodatée.
- Pas de fonctionnalités système réelles pour l’instant: les boutons `SFC`, `DISM`, `CHKDSK` écrivent des entrées `TODO` dans les logs.

## Build & Run

### Prérequis
- Windows 10/11
- .NET SDK 8.0+
- Visual Studio 2022 (optionnel)

### Visual Studio
1. Ouvrir `PCCare.sln`
2. Définir `PCCare` comme projet de démarrage
3. `Ctrl+Shift+B` puis `F5`

### CLI
```bash
dotnet restore PCCare.sln
dotnet build PCCare.sln -c Debug
dotnet run --project PCCare/PCCare.csproj
```

## Fichiers principaux de cette itération
- `PCCare/MainWindow.xaml`
- `PCCare/MainWindow.xaml.cs`
- `PCCare/ViewModels/MainViewModel.cs`
- `PCCare/Services/ILogService.cs`
- `PCCare/Services/FileLogService.cs`
