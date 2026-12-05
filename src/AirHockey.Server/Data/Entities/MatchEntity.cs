namespace AirHockey.Server.Data.Entities;

public class MatchEntity
{
    public int Id { get; set; }
    public string RoomId { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;          
    public string Player1Nickname { get; set; } = string.Empty;
    public string Player2Nickname { get; set; } = string.Empty;
    public int Score1 { get; set; }
    public int Score2 { get; set; }
    public string WinnerNickname { get; set; } = string.Empty;
    public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
    public int DurationSeconds { get; set; }
}