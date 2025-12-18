namespace Shared.Handler;

public interface IMessageHandler<in T> where T : class
{
    public void Handle(T message);
}