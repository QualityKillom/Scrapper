namespace Domain.Entities.Games;

public class GameLike
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid GameId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public Game? Game { get; private set; }

    protected GameLike() { }
    public GameLike(Guid gameId, Guid userId) { GameId = gameId; UserId = userId; }
}
