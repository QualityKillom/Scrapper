namespace Domain.Entities.Messenger;

public class DirectMessage
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ConversationId { get; private set; }
    public Guid SenderId { get; private set; }
    public string SenderName { get; private set; } = "";
    public string Content { get; private set; } = "";
    public bool IsRead { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public Conversation? Conversation { get; private set; }

    protected DirectMessage() { }
    public DirectMessage(Guid conversationId, Guid senderId, string senderName, string content)
    {
        ConversationId = conversationId;
        SenderId       = senderId;
        SenderName     = senderName;
        Content        = content;
    }

    public void MarkRead() => IsRead = true;
}
