namespace Domain.Entities.Games;

public class GameScore
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid GameId { get; private set; }
    public Guid UserId { get; private set; }
    public string UserName { get; private set; } = "";
    public int Score { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    protected GameScore() { }

    public GameScore(Guid gameId, Guid userId, string userName, int score)
    {
        GameId   = gameId;
        UserId   = userId;
        UserName = userName;
        Score    = score;
    }

    /// <summary>Update score only if the new score is higher (keep personal best).</summary>
    public void TryUpdate(int newScore)
    {
        if (newScore > Score)
        {
            Score     = newScore;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
