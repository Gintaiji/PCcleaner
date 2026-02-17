namespace PCCare.Models;

public class FileItem
{
    public string FullPath { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public DateTime LastWriteTime { get; init; }
}
