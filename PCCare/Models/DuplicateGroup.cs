namespace PCCare.Models;

public class DuplicateGroup
{
    public string Hash { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public List<DuplicateFileItem> Files { get; init; } = new();
}
