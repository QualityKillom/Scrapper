namespace Domain.Entities.ForSupport;

public class SupportTicket
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    // ── Кто создал ──────────────────────────────────────────
    public Guid UserId   { get; private set; }
    public string Subject { get; private set; } = string.Empty;

    // ── Кто взял в работу ───────────────────────────────────
    public Guid? AssignedStaffId { get; private set; }

    // ── Статус ──────────────────────────────────────────────
    public SupportTicketStatus Status { get; private set; } = SupportTicketStatus.Pending;

    // ── Оценка (после закрытия) ─────────────────────────────
    /// <summary>Оценка от пользователя (1..5). null — ещё не оценил.</summary>
    public int? Rating { get; private set; }
    public DateTime? RatedAt { get; private set; }

    // ── Аудит ───────────────────────────────────────────────
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; private set; }

    // ── Навигация ───────────────────────────────────────────
    public ICollection<SupportMessage> Messages { get; private set; } = new List<SupportMessage>();

    private SupportTicket() { }

    public SupportTicket(Guid userId, string subject)
    {
        if (userId == Guid.Empty) throw new ArgumentException("UserId required");
        if (string.IsNullOrWhiteSpace(subject)) throw new ArgumentException("Subject required");

        UserId  = userId;
        Subject = subject.Trim();
    }

    /// <summary>Модератор/админ берёт тикет в работу.</summary>
    public void AssignTo(Guid staffId)
    {
        if (staffId == Guid.Empty) throw new ArgumentException("StaffId required");
        AssignedStaffId = staffId;
        if (Status == SupportTicketStatus.Pending)
            Status = SupportTicketStatus.InProgress;
        Touch();
    }

    /// <summary>Закрыть как "Выполнено".</summary>
    public void Resolve()
    {
        Status   = SupportTicketStatus.Resolved;
        ClosedAt = DateTime.UtcNow;
        Touch();
    }

    /// <summary>Закрыть как "Отклонено".</summary>
    public void Reject()
    {
        Status   = SupportTicketStatus.Rejected;
        ClosedAt = DateTime.UtcNow;
        Touch();
    }

    /// <summary>Снова открыть (если модератор случайно закрыл).</summary>
    public void Reopen()
    {
        Status   = AssignedStaffId.HasValue ? SupportTicketStatus.InProgress : SupportTicketStatus.Pending;
        ClosedAt = null;
        Touch();
    }

    /// <summary>Пользователь ставит оценку модератору (1..5).</summary>
    public void SetRating(int rating)
    {
        if (rating is < 1 or > 5) throw new ArgumentException("Rating must be 1..5");
        if (Status != SupportTicketStatus.Resolved && Status != SupportTicketStatus.Rejected)
            throw new InvalidOperationException("Can rate only after ticket is closed");
        Rating  = rating;
        RatedAt = DateTime.UtcNow;
        Touch();
    }

    public void Touch() => UpdatedAt = DateTime.UtcNow;

    public bool IsOpen => Status is SupportTicketStatus.Pending or SupportTicketStatus.InProgress;
}
