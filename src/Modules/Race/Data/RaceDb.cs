using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class RaceDb(DbContextOptions<RaceDb> options) : DbContext(options)
{
    internal DbSet<RaceRoom> Rooms => Set<RaceRoom>();
    internal DbSet<BotMatchRecord> BotMatches => Set<BotMatchRecord>();

    internal DbSet<RaceCommandReceipt> CommandReceipts => Set<RaceCommandReceipt>();

    internal DbSet<RankedQueueEntry> RankedQueue => Set<RankedQueueEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var receipt = modelBuilder.Entity<RaceCommandReceipt>();
        receipt.ToTable("RaceCommandReceipts");
        receipt.Property(item => item.PlayerId).HasMaxLength(450);
        receipt.HasKey(item => new { item.MatchId, item.PlayerId, item.CommandId }).IsClustered(false);

        var queue = modelBuilder.Entity<RankedQueueEntry>();
        queue.ToTable("RankedRaceQueue");
        queue.HasKey(entry => entry.Position);
        queue.Property(entry => entry.PlayerId).HasMaxLength(450);
        queue.HasIndex(entry => entry.PlayerId).IsUnique();
        queue.HasIndex(entry => entry.OfferId);

        var room = modelBuilder.Entity<RaceRoom>();
        room.ToTable("RaceRooms");
        room.Property(item => item.HostId).HasMaxLength(450);
        room.Property(item => item.GuestId).HasMaxLength(450);
        room.Property(item => item.Version).IsRowVersion();
        room.HasIndex(item => item.NextUpdateAt);
        room.HasIndex(item => new { item.IsRanked, item.StartsAt });

        var bot = modelBuilder.Entity<BotMatchRecord>();
        bot.ToTable("BotMatches");
        bot.Property(item => item.OwnerId).HasMaxLength(450);
        bot.Property(item => item.Version).IsRowVersion();
        bot.HasIndex(item => new { item.OwnerId, item.Active }).IsUnique().HasFilter("[Active] = 1");
        bot.HasIndex(item => new { item.Active, item.DueAt });
        bot.HasIndex(item => new { item.OwnerId, item.CompletedAt });
    }
}
