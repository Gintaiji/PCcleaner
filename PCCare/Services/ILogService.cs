namespace PCCare.Services;

public interface ILogService
{
    string LogFilePath { get; }
    event Action<string>? LogAdded;
    Task LogAsync(string message);
}
