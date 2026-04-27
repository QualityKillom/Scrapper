using Domain.Entities.Messenger;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.DAL;
using Web.Identity.Entities;

namespace Web.Controllers;

[Authorize]
public class MessengerController : Controller
{
    private readonly WebDbContext _db;
    private readonly UserManager<WebUser> _users;

    public MessengerController(WebDbContext db, UserManager<WebUser> users)
    {
        _db    = db;
        _users = users;
    }

    // GET /Messenger — inbox
    public async Task<IActionResult> Index()
    {
        var me = await _users.GetUserAsync(User);
        if (me == null) return Challenge();

        var convos = await _db.Conversations
            .Where(c => c.User1Id == me.Id || c.User2Id == me.Id)
            .OrderByDescending(c => c.LastMessageAt)
            .Select(c => new ConvoCardVm
            {
                Id          = c.Id,
                OtherName   = c.User1Id == me.Id ? c.User2Name : c.User1Name,
                OtherId     = c.User1Id == me.Id ? c.User2Id   : c.User1Id,
                LastMessage = c.Messages.OrderByDescending(m => m.CreatedAt)
                               .Select(m => m.Content).FirstOrDefault() ?? "",
                LastAt      = c.LastMessageAt,
                UnreadCount = c.Messages.Count(m => !m.IsRead && m.SenderId != me.Id)
            }).ToListAsync();

        return View(convos);
    }

    // GET /Messenger/Open/{userId}
    public async Task<IActionResult> Open(Guid userId)
    {
        var me = await _users.GetUserAsync(User);
        if (me == null) return Challenge();
        if (userId == me.Id) return RedirectToAction("Index");

        // Find or create conversation
        var convo = await _db.Conversations.FirstOrDefaultAsync(c =>
            (c.User1Id == me.Id && c.User2Id == userId) ||
            (c.User1Id == userId && c.User2Id == me.Id));

        if (convo == null)
        {
            var other = await _users.FindByIdAsync(userId.ToString());
            if (other == null) return NotFound();
            convo = new Conversation(me.Id, me.Nick ?? me.UserName ?? me.Email!,
                                     userId, other.Nick ?? other.UserName ?? other.Email!);
            _db.Conversations.Add(convo);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction("Conversation", new { id = convo.Id });
    }

    // GET /Messenger/Conversation/{id}
    public async Task<IActionResult> Conversation(Guid id)
    {
        var me = await _users.GetUserAsync(User);
        if (me == null) return Challenge();

        var convo = await _db.Conversations
            .Include(c => c.Messages)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (convo == null || (convo.User1Id != me.Id && convo.User2Id != me.Id))
            return NotFound();

        // Mark unread as read
        var unread = convo.Messages.Where(m => !m.IsRead && m.SenderId != me.Id).ToList();
        unread.ForEach(m => m.MarkRead());
        if (unread.Any()) await _db.SaveChangesAsync();

        var otherName = convo.User1Id == me.Id ? convo.User2Name : convo.User1Name;
        var otherId   = convo.User1Id == me.Id ? convo.User2Id   : convo.User1Id;

        var vm = new ConversationVm
        {
            ConvoId   = convo.Id,
            OtherName = otherName,
            OtherId   = otherId,
            MyId      = me.Id,
            Messages  = convo.Messages.OrderBy(m => m.CreatedAt).Select(m => new MsgVm
            {
                Id         = m.Id,
                SenderId   = m.SenderId,
                SenderName = m.SenderName,
                Content    = m.Content,
                CreatedAt  = m.CreatedAt,
                IsMine     = m.SenderId == me.Id
            }).ToList()
        };
        return View(vm);
    }

    // POST /Messenger/Send
    [HttpPost]
    public async Task<IActionResult> Send([FromBody] SendRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Content)) return BadRequest();

        var me = await _users.GetUserAsync(User);
        if (me == null) return Unauthorized();

        var convo = await _db.Conversations.FindAsync(req.ConvoId);
        if (convo == null || (convo.User1Id != me.Id && convo.User2Id != me.Id))
            return NotFound();

        var msg = new DirectMessage(convo.Id, me.Id,
            me.Nick ?? me.UserName ?? me.Email!, req.Content.Trim()[..Math.Min(req.Content.Trim().Length, 4000)]);
        _db.DirectMessages.Add(msg);
        convo.UpdateLastMessage();
        await _db.SaveChangesAsync();

        return Ok(new
        {
            id        = msg.Id,
            content   = msg.Content,
            senderName= msg.SenderName,
            createdAt = msg.CreatedAt.ToString("HH:mm")
        });
    }

    // GET /Messenger/Poll/{convoId}?after=...
    [HttpGet]
    public async Task<IActionResult> Poll(Guid convoId, DateTime? after)
    {
        var me = await _users.GetUserAsync(User);
        if (me == null) return Unauthorized();

        var convo = await _db.Conversations.FindAsync(convoId);
        if (convo == null || (convo.User1Id != me.Id && convo.User2Id != me.Id))
            return NotFound();

        var since = after ?? DateTime.MinValue;
        var msgs = await _db.DirectMessages
            .Where(m => m.ConversationId == convoId && m.CreatedAt > since)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new
            {
                id         = m.Id,
                senderId   = m.SenderId,
                senderName = m.SenderName,
                content    = m.Content,
                createdAt  = m.CreatedAt,
                isMine     = m.SenderId == me.Id
            }).ToListAsync();

        // Mark incoming as read
        var unread = await _db.DirectMessages
            .Where(m => m.ConversationId == convoId && !m.IsRead && m.SenderId != me.Id)
            .ToListAsync();
        unread.ForEach(m => m.MarkRead());
        if (unread.Any()) await _db.SaveChangesAsync();

        return Ok(msgs);
    }

    // GET /Messenger/UnreadCount
    [HttpGet]
    public async Task<IActionResult> UnreadCount()
    {
        var me = await _users.GetUserAsync(User);
        if (me == null) return Unauthorized();

        var myConvoIds = await _db.Conversations
            .Where(c => c.User1Id == me.Id || c.User2Id == me.Id)
            .Select(c => c.Id).ToListAsync();

        var count = await _db.DirectMessages
            .Where(m => myConvoIds.Contains(m.ConversationId) && !m.IsRead && m.SenderId != me.Id)
            .CountAsync();

        return Ok(new { count });
    }

    // GET /Messenger/SearchUsers?q=
    [HttpGet]
    public async Task<IActionResult> SearchUsers(string q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 2) return Ok(new object[] { });
        var me = await _users.GetUserAsync(User);

        var users = await _users.Users
            .Where(u => u.Id != me!.Id &&
                        (EF.Functions.ILike(u.UserName!, "%" + q + "%") ||
                         (u.Nick != null && EF.Functions.ILike(u.Nick, "%" + q + "%"))))
            .Take(8)
            .Select(u => new { id = u.Id, name = u.Nick ?? u.UserName })
            .ToListAsync();

        return Ok(users);
    }

    // ── View Models ─────────────────────────────────────────────────
    public record ConvoCardVm
    {
        public Guid Id { get; init; }
        public Guid OtherId { get; init; }
        public string OtherName { get; init; } = "";
        public string LastMessage { get; init; } = "";
        public DateTime LastAt { get; init; }
        public int UnreadCount { get; init; }
    }

    public record ConversationVm
    {
        public Guid ConvoId { get; init; }
        public Guid OtherId { get; init; }
        public string OtherName { get; init; } = "";
        public Guid MyId { get; init; }
        public List<MsgVm> Messages { get; init; } = new();
    }

    public record MsgVm
    {
        public Guid Id { get; init; }
        public Guid SenderId { get; init; }
        public string SenderName { get; init; } = "";
        public string Content { get; init; } = "";
        public DateTime CreatedAt { get; init; }
        public bool IsMine { get; init; }
    }

    public record SendRequest(Guid ConvoId, string Content);
}
