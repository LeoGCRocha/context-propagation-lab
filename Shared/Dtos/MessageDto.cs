using Shared.Infra;

namespace Shared.Dtos;

public class MessageDto(string message, string origin) : MessageBase
{
    public string Message { get; set; } = message;
    public string Origin{ get; set; } = origin;
}