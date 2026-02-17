using Microsoft.VisualBasic.FileIO;

namespace PCCare.Services;

public class DeletionService : IDeletionService
{
    public Task<string> DeleteAsync(string filePath, bool simulationMode, bool sendToRecycleBin, string? quarantineFolder, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (simulationMode)
            {
                return $"[SIMULATION] Aucun déplacement/suppression effectué pour: {filePath}";
            }

            if (!File.Exists(filePath))
            {
                return $"Fichier introuvable: {filePath}";
            }

            if (sendToRecycleBin)
            {
                FileSystem.DeleteFile(filePath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                return $"Envoyé à la Corbeille: {filePath}";
            }

            if (string.IsNullOrWhiteSpace(quarantineFolder))
            {
                throw new InvalidOperationException("Le dossier de quarantaine est vide.");
            }

            Directory.CreateDirectory(quarantineFolder);
            var target = BuildUniqueDestinationPath(quarantineFolder, Path.GetFileName(filePath));
            File.Move(filePath, target);
            return $"Déplacé en quarantaine: {filePath} -> {target}";
        }, cancellationToken);
    }

    private static string BuildUniqueDestinationPath(string folder, string fileName)
    {
        var candidate = Path.Combine(folder, fileName);
        if (!File.Exists(candidate))
        {
            return candidate;
        }

        var name = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        var i = 1;

        while (true)
        {
            candidate = Path.Combine(folder, $"{name}_{i}{ext}");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
            i++;
        }
    }
}
