using System.Text;

namespace PCCare.Services;

public class FileLogService : ILogService
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public string LogFilePath { get; }
    public event Action<string>? LogAdded;

    public FileLogService()
    {
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PC Care",
            "Logs");

        Directory.CreateDirectory(baseDir);
        LogFilePath = Path.Combine(baseDir, $"pc-care-{DateTime.Now:yyyyMMdd-HHmmss}.log");
    }

    public async Task LogAsync(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";

        await _semaphore.WaitAsync();
        try
        {
            await File.AppendAllTextAsync(LogFilePath, line + Environment.NewLine, Encoding.UTF8);
        }
        finally
        {
            _semaphore.Release();
        }

        LogAdded?.Invoke(line);
    }
}
