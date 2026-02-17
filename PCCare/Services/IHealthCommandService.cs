using PCCare.Models;

namespace PCCare.Services;

public interface IHealthCommandService
{
    IReadOnlyList<HealthCommandDefinition> Commands { get; }
    Task<int> RunCommandAsync(HealthCommandDefinition command, Action<HealthCommandOutput> onOutput, CancellationToken cancellationToken = default);
}
