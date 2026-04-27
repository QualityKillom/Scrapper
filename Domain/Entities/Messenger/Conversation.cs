namespace Domain.Entities.Messenger;

public class Conversation
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid User1Id { get; private set; }
    public Guid User2Id { get; private set; }
    public string User1Name { get; private set; } = "";
    public string User2Name { get; private set; } = "";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime LastMessageAt { get; private set; } = DateTime.UtcNow;

    public ICollection<DirectMessage> Messages { get; private set; } = new List<DirectMessage>();

    protected Conversation() { }
    public Conversation(Guid user1Id, string user1Name, Guid user2Id, string user2Name)
    {
        User1Id   = user1Id;
        User1Name = user1Name;
        User2Id   = user2Id;
        User2Name = user2Name;
    }

    public void UpdateLastMessage() => LastMessageAt = DateTime.UtcNow;
}
