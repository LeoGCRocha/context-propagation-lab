namespace Shared.Dtos;

public record MessageDto
{
    public Guid Id { get; set; }
    public string Message { get; set; }
    public string Origin{ get; set; }

    private MessageDto() {}

    public MessageDto(string message, string origin)
    {
        Id = Guid.NewGuid();
        Message = message;
        Origin = origin;
    }
}