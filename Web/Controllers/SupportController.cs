using Domain.Entities.ForSupport;
using Infrastructure_Scrapper.DAL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.DAL;
using Web.Identity.Entities;
using Web.Models.ViewModels.Support;

namespace Web.Controllers;

[Authorize]
public class SupportController : Controller
{
    private readonly ServiceDbContext _db;
    private readonly WebDbContext     _webDb;
    private readonly UserManager<WebUser> _userManager;
    private readonly ILogger<SupportController> _logger;

    public SupportController(
        ServiceDbContext db,
        WebDbContext webDb,
        UserManager<WebUser> userManager,
        ILogger<SupportController> logger)
    {
        _db = db;
        _webDb = webDb;
        _userManager = userManager;
        _logger = logger;
    }

    // ════════════════════════════════════════════════════════════════
    //  ПОЛЬЗОВАТЕЛЬ: Мои тикеты
    // ════════════════════════════════════════════════════════════════
    public async Task<IActionResult> Index(string? status = null)
    {
        var userId = GetUserId();
        if (userId is null) return Challenge();

        var q = _db.SupportTickets.AsNoTracking().Where(t => t.UserId == userId.Value);

        if (Enum.TryParse<SupportTicketStatus>(status, true, out var st))
            q = q.Where(t => t.Status == st);

        var tickets = await q.OrderByDescending(t => t.UpdatedAt).ToListAsync();

        var items = new List<TicketListItemVm>();
        foreach (var t in tickets)
        {
            var msgCount = await _db.SupportMessages.CountAsync(m => m.TicketId == t.Id);
            items.Add(new TicketListItemVm
            {
                Id = t.Id,
                Subject = t.Subject,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                Rating    = t.Rating,
                MessageCount = msgCount
            });
        }

        return View(new TicketIndexVm
        {
            Tickets = items,
            StatusFilter = status
        });
    }

    // ── Создать новый тикет ─────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string subject, string text)
    {
        var userId = GetUserId();
        if (userId is null) return Challenge();

        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(text))
        {
            TempData["ErrorMessage"] = "Укажите тему и текст обращения.";
            return RedirectToAction(nameof(Index));
        }

        var ticket = new SupportTicket(userId.Value, subject);
        _db.SupportTickets.Add(ticket);

        var msg = new SupportMessage(ticket.Id, userId.Value, text, isFromStaff: false);
        _db.SupportMessages.Add(msg);

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Обращение отправлено. Ожидайте ответа.";
        return RedirectToAction(nameof(Chat), new { id = ticket.Id });
    }

    // ════════════════════════════════════════════════════════════════
    //  ЧАТ ПО ТИКЕТУ (и для пользователя, и для стаффа)
    // ════════════════════════════════════════════════════════════════
    public async Task<IActionResult> Chat(Guid id)
    {
        var userId = GetUserId();
        if (userId is null) return Challenge();

        var isStaff = User.IsInRole("Admin") || User.IsInRole("Moderator");

        var ticket = await _db.SupportTickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        // Простой пользователь может видеть только свои тикеты
        if (!isStaff && ticket.UserId != userId.Value) return Forbid();

        var messages = await _db.SupportMessages.AsNoTracking()
            .Where(m => m.TicketId == id)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync();

        // Собираем инфу о пользователе и стаффе
        var userIds = new HashSet<Guid> { ticket.UserId };
        if (ticket.AssignedStaffId.HasValue) userIds.Add(ticket.AssignedStaffId.Value);
        foreach (var m in messages) userIds.Add(m.SenderId);

        var users = await _webDb.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Nick, u.UserName, u.Avatar })
            .ToDictionaryAsync(u => u.Id);

        var vm = new TicketChatVm
        {
            Id           = ticket.Id,
            Subject      = ticket.Subject,
            Status       = ticket.Status,
            CreatedAt    = ticket.CreatedAt,
            ClosedAt     = ticket.ClosedAt,
            Rating       = ticket.Rating,
            UserId       = ticket.UserId,
            StaffId      = ticket.AssignedStaffId,
            IsStaffView  = isStaff
        };

        if (users.TryGetValue(ticket.UserId, out var u))
        {
            vm.UserNick = u.Nick ?? u.UserName;
            vm.UserAvatar = u.Avatar;
        }
        if (ticket.AssignedStaffId.HasValue && users.TryGetValue(ticket.AssignedStaffId.Value, out var s))
        {
            vm.StaffNick = s.Nick ?? s.UserName;
            vm.StaffAvatar = s.Avatar;
        }

        vm.Messages = messages.Select(m =>
        {
            users.TryGetValue(m.SenderId, out var sender);
            return new TicketMessageVm
            {
                Id         = m.Id,
                Text       = m.Text,
                IsFromStaff = m.IsFromStaff,
                CreatedAt  = m.CreatedAt,
                SenderNick = sender?.Nick ?? sender?.UserName,
                SenderAvatar = sender?.Avatar
            };
        }).ToList();

        return View(vm);
    }

    // ── Отправить сообщение в чат ───────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(Guid id, string text)
    {
        var userId = GetUserId();
        if (userId is null) return Challenge();

        var isStaff = User.IsInRole("Admin") || User.IsInRole("Moderator");

        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        if (!isStaff && ticket.UserId != userId.Value) return Forbid();

        if (!ticket.IsOpen)
        {
            TempData["ErrorMessage"] = "Тикет закрыт — ответ невозможен.";
            return RedirectToAction(nameof(Chat), new { id });
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            TempData["ErrorMessage"] = "Сообщение не может быть пустым.";
            return RedirectToAction(nameof(Chat), new { id });
        }

        // Если это первый ответ модератора — берём в работу автоматически
        if (isStaff && ticket.AssignedStaffId is null)
            ticket.AssignTo(userId.Value);

        var msg = new SupportMessage(ticket.Id, userId.Value, text, isFromStaff: isStaff);
        _db.SupportMessages.Add(msg);

        ticket.Touch();
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Chat), new { id });
    }

    // ── Пользователь ставит оценку после закрытия ───────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rate(Guid id, int rating)
    {
        var userId = GetUserId();
        if (userId is null) return Challenge();

        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();
        if (ticket.UserId != userId.Value) return Forbid();

        try
        {
            ticket.SetRating(rating);
            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Оценка {rating}★ сохранена. Спасибо!";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Chat), new { id });
    }

    // ════════════════════════════════════════════════════════════════
    //  АДМИН / МОДЕРАТОР
    // ════════════════════════════════════════════════════════════════
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> Admin(string? status = null, string? assigned = null)
    {
        var staffId = GetUserId();
        if (staffId is null) return Challenge();

        var q = _db.SupportTickets.AsNoTracking().AsQueryable();

        if (Enum.TryParse<SupportTicketStatus>(status, true, out var st))
            q = q.Where(t => t.Status == st);

        if (assigned == "me")
            q = q.Where(t => t.AssignedStaffId == staffId.Value);
        else if (assigned == "unassigned")
            q = q.Where(t => t.AssignedStaffId == null);

        var tickets = await q.OrderByDescending(t => t.UpdatedAt).Take(200).ToListAsync();

        var userIds = tickets.Select(t => t.UserId)
            .Concat(tickets.Where(t => t.AssignedStaffId.HasValue).Select(t => t.AssignedStaffId!.Value))
            .ToHashSet();

        var users = await _webDb.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.Nick, u.UserName, u.Avatar })
            .ToDictionaryAsync(u => u.Id);

        var items = new List<TicketListItemVm>();
        foreach (var t in tickets)
        {
            var msgCount = await _db.SupportMessages.CountAsync(m => m.TicketId == t.Id);
            var item = new TicketListItemVm
            {
                Id           = t.Id,
                Subject      = t.Subject,
                Status       = t.Status,
                CreatedAt    = t.CreatedAt,
                UpdatedAt    = t.UpdatedAt,
                Rating       = t.Rating,
                MessageCount = msgCount,
                IsAssignedToMe = t.AssignedStaffId == staffId
            };
            if (users.TryGetValue(t.UserId, out var u))
            {
                item.UserNick = u.Nick ?? u.UserName;
                item.UserAvatar = u.Avatar;
            }
            if (t.AssignedStaffId.HasValue && users.TryGetValue(t.AssignedStaffId.Value, out var s))
            {
                item.StaffNick = s.Nick ?? s.UserName;
                item.StaffAvatar = s.Avatar;
            }
            items.Add(item);
        }

        return View(new TicketIndexVm
        {
            Tickets = items,
            StatusFilter = status
        });
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Moderator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Take(Guid id)
    {
        var staffId = GetUserId();
        if (staffId is null) return Challenge();

        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        ticket.AssignTo(staffId.Value);
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Тикет взят в работу.";
        return RedirectToAction(nameof(Chat), new { id });
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Moderator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(Guid id)
    {
        var staffId = GetUserId();
        if (staffId is null) return Challenge();

        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        if (ticket.AssignedStaffId is null) ticket.AssignTo(staffId.Value);
        ticket.Resolve();
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Тикет помечен как выполненный.";
        return RedirectToAction(nameof(Chat), new { id });
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Moderator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id)
    {
        var staffId = GetUserId();
        if (staffId is null) return Challenge();

        var ticket = await _db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket is null) return NotFound();

        if (ticket.AssignedStaffId is null) ticket.AssignTo(staffId.Value);
        ticket.Reject();
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Тикет отклонён.";
        return RedirectToAction(nameof(Chat), new { id });
    }

    // ── Рейтинг сотрудников (для админ-панели) ──────────────────────
    [Authorize(Roles = "Admin,Moderator")]
    public async Task<IActionResult> Ratings()
    {
        // Берём тикеты где есть AssignedStaffId и Rating
        var data = await _db.SupportTickets.AsNoTracking()
            .Where(t => t.AssignedStaffId.HasValue)
            .GroupBy(t => t.AssignedStaffId!.Value)
            .Select(g => new
            {
                StaffId      = g.Key,
                AvgRating    = g.Where(t => t.Rating.HasValue).Average(t => (double?)t.Rating) ?? 0.0,
                Resolved     = g.Count(t => t.Status == SupportTicketStatus.Resolved),
                Rejected     = g.Count(t => t.Status == SupportTicketStatus.Rejected),
                TotalRatings = g.Count(t => t.Rating.HasValue)
            })
            .ToListAsync();

        var ids = data.Select(d => d.StaffId).ToHashSet();
        var users = await _webDb.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Nick, u.UserName, u.Avatar })
            .ToDictionaryAsync(u => u.Id);

        var vm = data.Select(d =>
        {
            users.TryGetValue(d.StaffId, out var u);
            return new StaffRatingVm
            {
                StaffId   = d.StaffId,
                Nick      = u?.Nick ?? u?.UserName,
                Avatar    = u?.Avatar,
                AvgRating = Math.Round(d.AvgRating, 2),
                Resolved  = d.Resolved,
                Rejected  = d.Rejected,
                TotalRatings = d.TotalRatings
            };
        })
        .OrderByDescending(x => x.AvgRating)
        .ToList();

        return View(vm);
    }

    // ── Helper ──────────────────────────────────────────────────────
    private Guid? GetUserId()
    {
        var idStr = _userManager.GetUserId(User);
        return Guid.TryParse(idStr, out var g) ? g : null;
    }
}
