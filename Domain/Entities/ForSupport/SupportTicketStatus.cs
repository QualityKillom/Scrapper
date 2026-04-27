namespace Domain.Entities.ForSupport;

public enum SupportTicketStatus
{
    /// <summary>Ожидает ответа модератора.</summary>
    Pending = 0,

    /// <summary>Взят в работу модератором — идёт переписка.</summary>
    InProgress = 1,

    /// <summary>Успешно решён.</summary>
    Resolved = 2,

    /// <summary>Отклонён модератором.</summary>
    Rejected = 3
}
