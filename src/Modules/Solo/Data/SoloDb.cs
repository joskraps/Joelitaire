using Joelitaire.Foundations.Eventing;
using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class SoloDb(DbContextOptions<SoloDb> options) : FoundationDbContext(options)
{
    internal DbSet<SoloRecord> Games => Set<SoloRecord>();

    internal DbSet<SoloCommandReceipt> CommandReceipts => Set<SoloCommandReceipt>();

    internal DbSet<DailyDeal> DailyDeals => Set<DailyDeal>();
    internal DbSet<WeeklyDealSchedule> WeeklyDealSchedules => Set<WeeklyDealSchedule>();
    internal DbSet<ChallengeDeal> ChallengeDeals => Set<ChallengeDeal>();

    internal DbSet<SoloBadgeAward> BadgeAwards => Set<SoloBadgeAward>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.MapOutbox();
        var daily = modelBuilder.Entity<DailyDeal>();
        daily.ToTable("SoloDailyDeals");
        daily.HasKey(deal => deal.Day);
        var weekly = modelBuilder.Entity<WeeklyDealSchedule>();
        weekly.ToTable("SoloWeeklyDealSchedules");
        weekly.HasKey(deal => deal.Week);
        var challenges = modelBuilder.Entity<ChallengeDeal>();
        challenges.ToTable("SoloChallengeDeals");
        challenges.HasKey(deal => deal.Day);
        var receipts = modelBuilder.Entity<SoloCommandReceipt>();
        receipts.ToTable("SoloCommandReceipts");
        receipts.HasKey(receipt => new { receipt.GameId, receipt.CommandId });
        receipts.HasOne<SoloRecord>().WithMany().HasForeignKey(receipt => receipt.GameId);

        var awards = modelBuilder.Entity<SoloBadgeAward>();
        awards.ToTable("SoloBadgeAwards");
        awards.HasKey(award => new { award.OwnerId, award.BadgeId });
        awards.Property(award => award.OwnerId).HasMaxLength(450);
        awards.Property(award => award.BadgeId).HasMaxLength(32);

        var games = modelBuilder.Entity<SoloRecord>();
        games.ToTable("SoloGames");
        games.HasKey(game => game.Id);
        games.Property(game => game.OwnerId).HasMaxLength(450);
        games.Property(game => game.Outcome).HasMaxLength(16);
        games.Property(game => game.Version).IsConcurrencyToken();
        games.Property(game => game.DrawCount).HasDefaultValue(1);
        games.HasIndex(game => new { game.OwnerId, game.Outcome });
        games.HasIndex(game => new { game.OwnerId, game.IsDaily, game.RankedPeriodStart });
        games.HasIndex(game => new { game.RankedPeriodStart, game.IsDaily, game.Outcome, game.OwnerId });
        games.HasIndex(game => game.OwnerId).IsUnique()
            .HasFilter("[RankedPeriodStart] IS NOT NULL AND [Outcome] = 'inProgress'");
        games.HasIndex(game => new { game.Outcome, game.Deadline });
        games.HasIndex(game => new { game.OwnerId, game.DailyPracticeDay }).IsUnique()
            .HasFilter("[DailyPracticeDay] IS NOT NULL AND [Outcome] = 'inProgress'");
        games.HasIndex(game => new { game.OwnerId, game.ChallengeDay })
            .IsUnique().HasFilter("[ChallengeDay] IS NOT NULL AND [Outcome] = 'inProgress'");
    }
}
