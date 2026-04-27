namespace Domain.Entities.Forum;

public class ThreadTag
{
    public Guid ThreadId { get; private set; }
    public Guid TagId { get; private set; }

    public Thread? Thread { get; private set; }
    public Tag? Tag { get; private set; }

    protected ThreadTag() { }
    public ThreadTag(Guid threadId, Guid tagId) { ThreadId = threadId; TagId = tagId; }
}
