using Domain.Entities.Forum;

namespace Web.Models.ViewModels.Forum;

public class ForumIndexViewModel
{
    public List<ForumCategoryViewModel> Categories { get; set; } = new();
    public int TotalThreads { get; set; }
    public int TotalPosts { get; set; }
}

public class ForumCategoryViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Icon { get; set; } = "fa-comments";
    public int ThreadCount { get; set; }
    public int PostCount { get; set; }
    public string? LastThreadTitle { get; set; }
    public DateTime? LastActivity { get; set; }
}

public class ThreadListViewModel
{
    public ForumCategory Category { get; set; } = null!;
    public List<ThreadSummaryViewModel> Threads { get; set; } = new();
    public int TotalThreads { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalThreads / (double)PageSize);
    public List<Tag> AllTags { get; set; } = new();
}

public class ThreadSummaryViewModel
{
    public Domain.Entities.Forum.Thread Thread { get; set; } = null!;
    public int PostCount { get; set; }
    public string? AuthorNick { get; set; }
    public string? AuthorAvatar { get; set; }
}

public class ThreadDetailViewModel
{
    public Domain.Entities.Forum.Thread Thread { get; set; } = null!;
    public List<PostViewModel> Posts { get; set; } = new();
    public bool IsAuthenticated { get; set; }
    public Guid? CurrentUserId { get; set; }
}

public class PostViewModel
{
    public Post Post { get; set; } = null!;
    public string AuthorNick { get; set; } = "Пользователь";
    public string? AuthorAvatar { get; set; }
    public int LikeCount { get; set; }
    public bool UserLiked { get; set; }
    public bool IsAuthor { get; set; }
}

public class CreateThreadViewModel
{
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string? ImageUrl { get; set; }
    public List<Guid> SelectedTagIds { get; set; } = new();
    public List<Tag> AllTags { get; set; } = new();
}
