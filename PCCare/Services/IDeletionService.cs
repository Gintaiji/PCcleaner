namespace PCCare.Services;

public interface IDeletionService
{
    Task<string> DeleteAsync(string filePath, bool simulationMode, bool sendToRecycleBin, string? quarantineFolder, CancellationToken cancellationToken = default);
}
