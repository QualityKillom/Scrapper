namespace Domain.Entities.Forum;

public class ForumCategory
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string Icon { get; private set; } = "fa-comments";
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public ICollection<Thread> Threads { get; private set; } = new List<Thread>();

    protected ForumCategory() { }
    public ForumCategory(string name, string description, string icon = "fa-comments", int sortOrder = 0)
    {
        Name = name; Description = description; Icon = icon; SortOrder = sortOrder;
    }
    public void Update(string name, string description, string icon) { Name = name; Description = description; Icon = icon; }
    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;
}
