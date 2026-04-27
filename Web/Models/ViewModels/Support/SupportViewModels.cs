using Domain.Entities.ForSupport;

namespace Web.Models.ViewModels.Support;

public class TicketListItemVm
{
    public Guid   Id             { get; set; }
    public string Subject        { get; set; } = "";
    public SupportTicketStatus Status { get; set; }
    public DateTime CreatedAt    { get; set; }
    public DateTime UpdatedAt    { get; set; }
    public int?    Rating        { get; set; }
    public int     MessageCount  { get; set; }

    // Для админского списка — инфа о пользователе
    public string? UserNick    { get; set; }
    public string? UserAvatar  { get; set; }

    // Для админского списка — кто взял тикет
    public string? StaffNick   { get; set; }
    public string? StaffAvatar { get; set; }
    public bool   IsAssignedToMe { get; set; }
}

public class TicketIndexVm
{
    public List<TicketListItemVm> Tickets { get; set; } = new();
    public int Page       { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public string? StatusFilter { get; set; }
}

public class TicketMessageVm
{
    public Guid     Id          { get; set; }
    public string   Text        { get; set; } = "";
    public bool     IsFromStaff { get; set; }
    public DateTime CreatedAt   { get; set; }
    public string?  SenderNick  { get; set; }
    public string?  SenderAvatar{ get; set; }
}

public class TicketChatVm
{
    public Guid                    Id             { get; set; }
    public string                  Subject        { get; set; } = "";
    public SupportTicketStatus     Status         { get; set; }
    public DateTime                CreatedAt      { get; set; }
    public DateTime?               ClosedAt       { get; set; }
    public int?                    Rating         { get; set; }

    public string?                 UserNick       { get; set; }
    public string?                 UserAvatar     { get; set; }
    public Guid                    UserId         { get; set; }

    public string?                 StaffNick      { get; set; }
    public string?                 StaffAvatar    { get; set; }
    public Guid?                   StaffId        { get; set; }

    public List<TicketMessageVm>   Messages       { get; set; } = new();

    /// <summary>Просматривает админ/модер (true) или сам автор тикета (false)?</summary>
    public bool IsStaffView { get; set; }
}

public class StaffRatingVm
{
    public Guid    StaffId   { get; set; }
    public string? Nick      { get; set; }
    public string? Avatar    { get; set; }
    public double  AvgRating { get; set; }
    public int     Resolved  { get; set; }
    public int     Rejected  { get; set; }
    public int     TotalRatings { get; set; }
}
