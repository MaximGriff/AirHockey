using AirHockey.Server.Data;
using AirHockey.Server.Data.Entities;
using AirHockey.Server.Services;
using AirHockey.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace AirHockey.Server.Services;

public class MatchService
{
    private readonly AppDbContext _db;

    public MatchService(AppDbContext db)
    {
        _db = db;
    }

    public async Task SaveMatchAsync(RoomManager.Room room)
    {
        if (room.GameState is null) return;

        var state = room.GameState;
        var players = room.Players.Where(p => !p.IsBot).ToList();

        string player1 = players.ElementAtOrDefault(0)?.Nickname ?? "Unknown";
        string player2 = room.Mode == GameMode.PlayerVsBot
            ? "Bot"
            : players.ElementAtOrDefault(1)?.Nickname ?? "Unknown";

        string winner = state.ScoreLeft > state.ScoreRight ? player1 : player2;
        if (state.ScoreLeft == state.ScoreRight) winner = "Draw";

        var match = new MatchEntity
        {
            RoomId = room.Id,
            Mode = room.Mode.ToString(),
            Player1Nickname = player1,
            Player2Nickname = player2,
            Score1 = state.ScoreLeft,
            Score2 = state.ScoreRight,
            WinnerNickname = winner,
            PlayedAt = DateTime.UtcNow,
            DurationSeconds = 0 // можно потом добавить нормальный подсчёт
        };

        _db.Matches.Add(match);

        // Обновляем статистику игроков
        await UpdatePlayerStatsAsync(player1, state.ScoreLeft, state.ScoreRight, winner == player1);

        if (room.Mode == GameMode.PlayerVsPlayer)
        {
            await UpdatePlayerStatsAsync(player2, state.ScoreRight, state.ScoreLeft, winner == player2);
        }

        await _db.SaveChangesAsync();
    }

    private async Task UpdatePlayerStatsAsync(string nickname, int goalsScored, int goalsConceded, bool isWinner)
    {
        var stats = await _db.PlayerStats.FirstOrDefaultAsync(x => x.Nickname == nickname);

        if (stats is null)
        {
            stats = new PlayerStatsEntity { Nickname = nickname };
            _db.PlayerStats.Add(stats);
        }

        stats.GamesPlayed++;
        stats.GoalsScored += goalsScored;
        stats.GoalsConceded += goalsConceded;

        if (isWinner) stats.Wins++;
        else stats.Losses++;
    }

    public async Task<List<MatchEntity>> GetRecentMatchesAsync(int count = 20)
    {
        return await _db.Matches
            .OrderByDescending(m => m.PlayedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<PlayerStatsEntity?> GetPlayerStatsAsync(string nickname)
    {
        return await _db.PlayerStats
            .FirstOrDefaultAsync(x => x.Nickname == nickname);
    }

    public async Task<List<PlayerStatsEntity>> GetLeaderboardAsync(int count = 10)
    {
        return await _db.PlayerStats
            .OrderByDescending(x => x.Wins)
            .ThenByDescending(x => x.GoalsScored)
            .Take(count)
            .ToListAsync();
    }
}