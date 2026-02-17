using System.Security.Cryptography;
using PCCare.Models;

namespace PCCare.Services;

public class DuplicateFinderService : IDuplicateFinderService
{
    public Task<IReadOnlyList<DuplicateGroup>> FindDuplicatesAsync(string rootFolder, Action<string>? progress = null, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var filesBySize = new Dictionary<long, List<string>>();
            var scanned = 0;

            foreach (var file in EnumerateFilesSafe(rootFolder, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var info = new FileInfo(file);
                    if (!filesBySize.TryGetValue(info.Length, out var files))
                    {
                        files = new List<string>();
                        filesBySize[info.Length] = files;
                    }

                    files.Add(file);
                    scanned++;
                    if (scanned % 100 == 0)
                    {
                        progress?.Invoke($"Fichiers analysés: {scanned}");
                    }
                }
                catch
                {
                    // Ignorer.
                }
            }

            var candidateGroups = filesBySize.Where(kvp => kvp.Value.Count > 1).ToList();
            progress?.Invoke($"Groupes candidats (même taille): {candidateGroups.Count}");

            var duplicates = new List<DuplicateGroup>();

            foreach (var group in candidateGroups)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var hashGroups = new Dictionary<string, List<string>>();

                foreach (var file in group.Value)
                {
                    var hash = ComputeSha256(file);
                    if (!hashGroups.TryGetValue(hash, out var hashFiles))
                    {
                        hashFiles = new List<string>();
                        hashGroups[hash] = hashFiles;
                    }

                    hashFiles.Add(file);
                }

                foreach (var hashGroup in hashGroups.Where(h => h.Value.Count > 1))
                {
                    duplicates.Add(new DuplicateGroup
                    {
                        Hash = hashGroup.Key,
                        SizeBytes = group.Key,
                        Files = hashGroup.Value.Select(path => new DuplicateFileItem
                        {
                            FullPath = path,
                            SizeBytes = group.Key
                        }).ToList()
                    });
                }
            }

            progress?.Invoke($"Doublons trouvés: {duplicates.Count} groupes");
            return (IReadOnlyList<DuplicateGroup>)duplicates;
        }, cancellationToken);
    }

    private static string ComputeSha256(string filePath)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(filePath);
        var hash = sha.ComputeHash(stream);
        return Convert.ToHexString(hash);
    }

    private static IEnumerable<string> EnumerateFilesSafe(string rootFolder, CancellationToken cancellationToken)
    {
        var dirs = new Stack<string>();
        dirs.Push(rootFolder);

        while (dirs.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = dirs.Pop();

            IEnumerable<string> subDirs;
            try
            {
                subDirs = Directory.EnumerateDirectories(current);
            }
            catch
            {
                continue;
            }

            foreach (var subDir in subDirs)
            {
                dirs.Push(subDir);
            }

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(current);
            }
            catch
            {
                continue;
            }

            foreach (var file in files)
            {
                yield return file;
            }
        }
    }
}
