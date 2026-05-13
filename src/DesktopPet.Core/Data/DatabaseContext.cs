using Microsoft.EntityFrameworkCore;
using DesktopPet.Shared.Models;

namespace DesktopPet.Core.Data;

/// <summary>
/// 数据库上下文
/// </summary>
public class DatabaseContext : DbContext
{
    public DbSet<AppUsage> AppUsages { get; set; } = null!;
    public DbSet<WebsiteVisit> WebsiteVisits { get; set; } = null!;
    public DbSet<UserAway> UserAways { get; set; } = null!;
    public DbSet<EmotionLog> EmotionLogs { get; set; } = null!;
    public DbSet<DailyReport> DailyReports { get; set; } = null!;
    public DbSet<Achievement> Achievements { get; set; } = null!;
    public DbSet<ChatHistory> ChatHistories { get; set; } = null!;

    private readonly string? _connectionString;

    public DatabaseContext(string connectionString = "Data Source=DesktopPet.db")
    {
        _connectionString = connectionString;
    }

    public DatabaseContext(DbContextOptions<DatabaseContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (_connectionString != null)
            options.UseSqlite(_connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppUsage>(entity =>
        {
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.AppName);
        });

        modelBuilder.Entity<WebsiteVisit>(entity =>
        {
            entity.HasIndex(e => e.StartTime);
        });

        modelBuilder.Entity<EmotionLog>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
        });

        modelBuilder.Entity<DailyReport>(entity =>
        {
            entity.HasIndex(e => e.ReportDate).IsUnique();
        });

        modelBuilder.Entity<ChatHistory>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
        });

        modelBuilder.Entity<Achievement>(entity =>
        {
            entity.HasIndex(e => e.AchievementId).IsUnique();
        });
    }
}
