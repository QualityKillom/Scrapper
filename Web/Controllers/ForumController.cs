using Infrastructure_Scrapper.Repositories.Forum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web.Identity.Entities;
using Web.Models.ViewModels.Forum;

namespace Web.Controllers;

public class ForumController : Controller
{
    private readonly ForumRepository _forum;
    private readonly UserManager<WebUser> _userManager;
    private readonly ILogger<ForumController> _logger;

    public ForumController(ForumRepository forum, UserManager<WebUser> userManager, ILogger<ForumController> logger)
    {
        _forum = forum;
        _userManager = userManager;
        _logger = logger;
    }

    // GET /Forum
    public async Task<IActionResult> Index()
    {
        var cats = await _forum.GetCategoriesAsync();
        var vm = new ForumIndexViewModel();

        foreach (var cat in cats)
        {
            var (threads, threadCount) = await _forum.GetThreadsAsync(cat.Id, 1, 1);
            int postCount = 0;
            var (allThreads, _) = await _forum.GetThreadsAsync(cat.Id, 1, 1000);
            foreach (var t in allThreads)
                postCount += await _forum.GetPostCountAsync(t.Id);

            vm.Categories.Add(new ForumCategoryViewModel
            {
                Id           = cat.Id,
                Name         = cat.Name,
                Description  = cat.Description,
                Icon         = cat.Icon,
                ThreadCount  = threadCount,
                PostCount    = postCount,
                LastThreadTitle = threads.FirstOrDefault()?.Title,
                LastActivity    = threads.FirstOrDefault()?.UpdatedAt,
            });
            vm.TotalThreads += threadCount;
            vm.TotalPosts   += postCount;
        }

        return View(vm);
    }

    // GET /Forum/Category/{id}
    public async Task<IActionResult> Category(Guid id, int page = 1)
    {
        var category = await _forum.GetCategoryAsync(id);
        if (category == null) return NotFound();

        const int pageSize = 20;
        var (threads, total) = await _forum.GetThreadsAsync(id, page, pageSize);
        var allTags = await _forum.GetTagsAsync();

        var summaries = new List<ThreadSummaryViewModel>();
        foreach (var t in threads)
        {
            var postCount = await _forum.GetPostCountAsync(t.Id);
            WebUser? author = null;
            try { author = await _userManager.FindByIdAsync(t.AuthorId.ToString()); } catch { }
            summaries.Add(new ThreadSummaryViewModel
            {
                Thread      = t,
                PostCount   = postCount,
                AuthorNick  = author?.Nick ?? author?.UserName ?? "Пользователь",
                AuthorAvatar = author?.Avatar,
            });
        }

        return View(new ThreadListViewModel
        {
            Category     = category,
            Threads      = summaries,
            TotalThreads = total,
            Page         = page,
            PageSize     = pageSize,
            AllTags      = allTags,
        });
    }

    // GET /Forum/Thread/{id}
    public async Task<IActionResult> Thread(Guid id)
    {
        var thread = await _forum.GetThreadAsync(id);
        if (thread == null) return NotFound();

        var posts = await _forum.GetPostsAsync(id);
        var currentUser = User.Identity?.IsAuthenticated == true
            ? await _userManager.GetUserAsync(User)
            : null;

        var postVms = new List<PostViewModel>();
        foreach (var p in posts)
        {
            WebUser? author = null;
            try { author = await _userManager.FindByIdAsync(p.AuthorId.ToString()); } catch { }
            var likeCount = await _forum.GetLikeCountAsync(p.Id);
            var userLiked = currentUser != null && await _forum.UserLikedPostAsync(p.Id, currentUser.Id);

            postVms.Add(new PostViewModel
            {
                Post         = p,
                AuthorNick   = author?.Nick ?? author?.UserName ?? "Пользователь",
                AuthorAvatar = author?.Avatar,
                LikeCount    = likeCount,
                UserLiked    = userLiked,
                IsAuthor     = currentUser?.Id == p.AuthorId,
            });
        }

        return View(new ThreadDetailViewModel
        {
            Thread          = thread,
            Posts           = postVms,
            IsAuthenticated = currentUser != null,
            CurrentUserId   = currentUser?.Id,
        });
    }

    // GET /Forum/Create/{categoryId}
    [Authorize]
    public async Task<IActionResult> Create(Guid categoryId)
    {
        var tags = await _forum.GetTagsAsync();
        return View(new CreateThreadViewModel { CategoryId = categoryId, AllTags = tags });
    }

    // POST /Forum/Create
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateThreadViewModel vm)
    {
        if (!ModelState.IsValid) { vm.AllTags = await _forum.GetTagsAsync(); return View(vm); }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        try
        {
            var thread = await _forum.CreateThreadAsync(vm.CategoryId, user.Id, vm.Title, vm.Content, vm.SelectedTagIds, vm.ImageUrl);
            return RedirectToAction(nameof(Thread), new { id = thread.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating thread");
            ModelState.AddModelError("", "Ошибка при создании темы.");
            vm.AllTags = await _forum.GetTagsAsync();
            return View(vm);
        }
    }

    // POST /Forum/Reply
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(Guid threadId, string content)
    {
        if (string.IsNullOrWhiteSpace(content)) return BadRequest();
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        await _forum.CreatePostAsync(threadId, user.Id, content);
        return RedirectToAction(nameof(Thread), new { id = threadId });
    }

    // POST /Forum/Like
    [HttpPost, Authorize]
    public async Task<IActionResult> Like(Guid postId, Guid threadId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        await _forum.ToggleLikeAsync(postId, user.Id);
        return RedirectToAction(nameof(Thread), new { id = threadId });
    }
}
