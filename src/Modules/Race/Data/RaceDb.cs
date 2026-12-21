using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Race;

public sealed class RaceDb(DbContextOptions<RaceDb> options) : DbContext(options)
{
    internal DbSet<RaceRoom> Rooms => Set<RaceRoom>();
    internal DbSet<BotMatchRecord> BotMatches => Set<BotMatchRecord>();
    internal DbSet<CoopRoom> CoopRooms => Set<CoopRoom>();
    internal DbSet<Friendship> Friendships => Set<Friendship>();
    internal DbSet<GameInvite> GameInvites => Set<GameInvite>();
    internal DbSet<SocialPresence> SocialPresences => Set<SocialPresence>();

    internal DbSet<RaceCommandReceipt> CommandReceipts => Set<RaceCommandReceipt>();

    internal DbSet<RankedQueueEntry> RankedQueue => Set<RankedQueueEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var friendship = modelBuilder.Entity<Friendship>();
        friendship.ToTable("Friendships");
        friendship.Property(row => row.Id).HasMaxLength(64);
        friendship.Property(row => row.SenderId).HasMaxLength(450);
        friendship.Property(row => row.RecipientId).HasMaxLength(450);
        friendship.HasIndex(row => row.SenderId);
        friendship.HasIndex(row => row.RecipientId);

        var invites = modelBuilder.Entity<GameInvite>();
        invites.ToTable("GameInvites");
        invites.Property(row => row.SenderId).HasMaxLength(450);
        invites.Property(row => row.RecipientId).HasMaxLength(450);
        invites.Property(row => row.Mode).HasMaxLength(32);
        invites.Property(row => row.Status).HasMaxLength(16);
        invites.HasIndex(row => new { row.SenderId, row.ExpiresAt });
        invites.HasIndex(row => new { row.RecipientId, row.ExpiresAt });

        var presence = modelBuilder.Entity<SocialPresence>();
        presence.ToTable("SocialPresence");
        presence.HasKey(row => row.PlayerId);
        presence.Property(row => row.PlayerId).HasMaxLength(450);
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

        var coop = modelBuilder.Entity<CoopRoom>();
        coop.ToTable("CoopRooms");
        coop.Property(item => item.HostId).HasMaxLength(450);
        coop.Property(item => item.GuestId).HasMaxLength(450);
        coop.Property(item => item.Status).HasMaxLength(16);
        coop.Property(item => item.Version).IsConcurrencyToken();
        coop.HasIndex(item => item.NextCheckAt);
        coop.HasIndex(item => new { item.HostId, item.CompletedAt });
        coop.HasIndex(item => new { item.GuestId, item.CompletedAt });

        var bot = modelBuilder.Entity<BotMatchRecord>();
        bot.ToTable("BotMatches");
        bot.Property(item => item.OwnerId).HasMaxLength(450);
        bot.Property(item => item.Version).IsRowVersion();
        bot.HasIndex(item => new { item.OwnerId, item.Active }).IsUnique().HasFilter("[Active] = 1");
        bot.HasIndex(item => new { item.Active, item.DueAt });
        bot.HasIndex(item => new { item.OwnerId, item.CompletedAt });
    }
}
