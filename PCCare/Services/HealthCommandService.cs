using System.Diagnostics;
using PCCare.Models;

namespace PCCare.Services;

public class HealthCommandService : IHealthCommandService
{
    public IReadOnlyList<HealthCommandDefinition> Commands { get; } =
    [
        new("SFC /SCANNOW", "sfc", "/scannow", true),
        new("DISM RestoreHealth", "DISM", "/Online /Cleanup-Image /RestoreHealth", true),
        new("CHKDSK C: /scan", "chkdsk", "C: /scan", true)
    ];

    public async Task<int> RunCommandAsync(HealthCommandDefinition command, Action<HealthCommandOutput> onOutput, CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = command.FileName,
            Arguments = command.Arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };

        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                onOutput(new HealthCommandOutput(DateTime.Now, "stdout", e.Data));
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                onOutput(new HealthCommandOutput(DateTime.Now, "stderr", e.Data));
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException($"Échec du démarrage de {command.FileName}.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                }
            }
            catch
            {
                // no-op
            }
        });

        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
    }
}
