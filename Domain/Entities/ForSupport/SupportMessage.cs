namespace Domain.Entities.ForSupport;

public class SupportMessage
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid TicketId { get; private set; }
    public SupportTicket? Ticket { get; private set; }

    public Guid SenderId  { get; private set; }
    /// <summary>true — сообщение от модератора/админа, false — от пользователя.</summary>
    public bool IsFromStaff { get; private set; }

    public string Text { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private SupportMessage() { }

    public SupportMessage(Guid ticketId, Guid senderId, string text, bool isFromStaff)
    {
        if (ticketId == Guid.Empty)         throw new ArgumentException("TicketId required");
        if (senderId == Guid.Empty)         throw new ArgumentException("SenderId required");
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Text required");

        TicketId    = ticketId;
        SenderId    = senderId;
        Text        = text.Trim();
        IsFromStaff = isFromStaff;
    }
}
