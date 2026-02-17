using PCCare.Models;

namespace PCCare.Services;

public interface IDuplicateFinderService
{
    Task<IReadOnlyList<DuplicateGroup>> FindDuplicatesAsync(string rootFolder, Action<string>? progress = null, CancellationToken cancellationToken = default);
}
