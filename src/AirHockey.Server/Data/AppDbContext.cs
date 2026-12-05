using Microsoft.EntityFrameworkCore;
using AirHockey.Server.Data.Entities;

namespace AirHockey.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<MatchEntity> Matches => Set<MatchEntity>();
    public DbSet<PlayerStatsEntity> PlayerStats => Set<PlayerStatsEntity>();
}