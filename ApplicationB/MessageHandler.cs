using Shared.Dtos;
using Shared.Handler;

namespace ApplicationB;

public class MessageHandler(ILogger<MessageHandler> logger) : IMessageHandler<MessageDto>
{
    private ILogger<MessageHandler> Logger { get; set; } = logger;

    public void Handle(MessageDto message)
    {
        Logger.LogInformation("{MessageId} / {MessageMessage} / {MessageOrigin}", message.Id, message.Message, message.Origin);
    }
}