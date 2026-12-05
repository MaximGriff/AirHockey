namespace AirHockey.Server.Data.Entities;

public class PlayerStatsEntity
{
    public int Id { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public int GamesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int GoalsScored { get; set; }
    public int GoalsConceded { get; set; }
}