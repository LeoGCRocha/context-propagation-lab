namespace Shared.Infra.Interfaces;

public interface IConsumerBase
{
    public Task StartAsync(CancellationToken cancellationToken);
}