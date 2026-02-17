using PCCare.Models;

namespace PCCare.Services;

public interface IDiskSpaceService
{
    Task<IReadOnlyList<FileItem>> GetLargestFilesAsync(string rootFolder, int take, CancellationToken cancellationToken = default);
}
