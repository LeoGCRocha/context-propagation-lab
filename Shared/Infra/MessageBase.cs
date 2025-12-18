namespace Shared.Infra;

public abstract class MessageBase
{
    public Guid Id { get; private set; } = Guid.NewGuid();
}