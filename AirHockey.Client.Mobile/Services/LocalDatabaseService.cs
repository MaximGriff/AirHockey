using SQLite;

namespace AirHockey.Client.Mobile.Services;

public class LocalDatabaseService
{
    private SQLiteAsyncConnection? _db;

    private async Task InitAsync()
    {
        if (_db is not null) return;

        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "airhockey_local.db3");
        _db = new SQLiteAsyncConnection(dbPath);

        await _db.CreateTableAsync<LocalMatchRecord>();
        await _db.CreateTableAsync<LocalLeaderboardRecord>();
    }

    // Сохраняем только матчи текущего пользователя
    public async Task SaveUserMatchesAsync(string nickname, IEnumerable<MatchHistoryDto> serverMatches)
    {
        await InitAsync();

        var myMatches = serverMatches
            .Where(m => m.Player1Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase) ||
                        m.Player2Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase))
            .Select(m => new LocalMatchRecord
            {
                Mode = m.Mode,
                Player1Nickname = m.Player1Nickname,
                Player2Nickname = m.Player2Nickname,
                Score1 = m.Score1,
                Score2 = m.Score2,
                WinnerNickname = m.WinnerNickname
            })
            .ToList();

        await _db!.DeleteAllAsync<LocalMatchRecord>();
        await _db.InsertAllAsync(myMatches);
    }

    // Кэшируем таблицу лидеров для офлайн-просмотра
    public async Task SaveLeaderboardAsync(IEnumerable<PlayerStatsDto> leaderboard)
    {
        await InitAsync();

        var records = leaderboard.Select(p => new LocalLeaderboardRecord
        {
            Nickname = p.Nickname,
            GamesPlayed = p.GamesPlayed,
            Wins = p.Wins,
            Losses = p.Losses,
            GoalsScored = p.GoalsScored
        }).ToList();

        await _db!.DeleteAllAsync<LocalLeaderboardRecord>();
        await _db.InsertAllAsync(records);
    }

    public async Task<List<MatchHistoryDto>> GetCachedMatchesAsync()
    {
        await InitAsync();
        var list = await _db!.Table<LocalMatchRecord>().ToListAsync();
        return list.Select(m => new MatchHistoryDto
        {
            Mode = m.Mode,
            Player1Nickname = m.Player1Nickname,
            Player2Nickname = m.Player2Nickname,
            Score1 = m.Score1,
            Score2 = m.Score2,
            WinnerNickname = m.WinnerNickname
        }).ToList();
    }

    public async Task<List<PlayerStatsDto>> GetCachedLeaderboardAsync()
    {
        await InitAsync();
        var list = await _db!.Table<LocalLeaderboardRecord>().ToListAsync();
        return list.Select(p => new PlayerStatsDto
        {
            Nickname = p.Nickname,
            GamesPlayed = p.GamesPlayed,
            Wins = p.Wins,
            Losses = p.Losses,
            GoalsScored = p.GoalsScored
        }).ToList();
    }
}

public class LocalMatchRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string Player1Nickname { get; set; } = string.Empty;
    public string Player2Nickname { get; set; } = string.Empty;
    public int Score1 { get; set; }
    public int Score2 { get; set; }
    public string WinnerNickname { get; set; } = string.Empty;
}

public class LocalLeaderboardRecord
{
    [PrimaryKey]
    public string Nickname { get; set; } = string.Empty;
    public int GamesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int GoalsScored { get; set; }
}
