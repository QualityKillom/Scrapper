namespace Domain.Entities.Forum;

public class Tag
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = "";
    public string Color { get; private set; } = "#7c4dff";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public ICollection<ThreadTag> Threads { get; private set; } = new List<ThreadTag>();

    protected Tag() { }
    public Tag(string name, string color = "#7c4dff") { Name = name; Color = color; }
}
