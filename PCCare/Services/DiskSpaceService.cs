using PCCare.Models;

namespace PCCare.Services;

public class DiskSpaceService : IDiskSpaceService
{
    public Task<IReadOnlyList<FileItem>> GetLargestFilesAsync(string rootFolder, int take, CancellationToken cancellationToken = default)
    {
        return Task.Run(() =>
        {
            var result = new List<FileItem>();

            foreach (var file in EnumerateFilesSafe(rootFolder, cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var info = new FileInfo(file);
                    result.Add(new FileItem
                    {
                        FullPath = info.FullName,
                        SizeBytes = info.Length,
                        LastWriteTime = info.LastWriteTime
                    });
                }
                catch
                {
                    // Ignorer les fichiers non accessibles.
                }
            }

            return (IReadOnlyList<FileItem>)result
                .OrderByDescending(f => f.SizeBytes)
                .Take(take)
                .ToList();
        }, cancellationToken);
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
