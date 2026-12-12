using Joelitaire.Foundations.Eventing;
using Joelitaire.Foundations.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Joelitaire.Modules.Solo;

public sealed class SoloDb(DbContextOptions<SoloDb> options) : FoundationDbContext(options)
{
    internal DbSet<SoloRecord> Games => Set<SoloRecord>();

    internal DbSet<SoloCommandReceipt> CommandReceipts => Set<SoloCommandReceipt>();

    internal DbSet<DailyDeal> DailyDeals => Set<DailyDeal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.MapOutbox();
        var daily = modelBuilder.Entity<DailyDeal>();
        daily.ToTable("SoloDailyDeals");
        daily.HasKey(deal => deal.Day);
        var receipts = modelBuilder.Entity<SoloCommandReceipt>();
        receipts.ToTable("SoloCommandReceipts");
        receipts.HasKey(receipt => new { receipt.GameId, receipt.CommandId });
        receipts.HasOne<SoloRecord>().WithMany().HasForeignKey(receipt => receipt.GameId);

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
    }
}
