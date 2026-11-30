using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mundialito.Domain.Matches;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;

namespace Mundialito.Infrastructure.Persistence.Configurations;

internal sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Name).HasMaxLength(Team.NameMaxLength).IsRequired();
        builder.Property(t => t.City).HasMaxLength(Team.CityMaxLength);
        builder.HasIndex(t => t.Name).IsUnique();
        builder.Ignore(t => t.DomainEvents);
    }
}

internal sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable("Players");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.FirstName).HasMaxLength(Player.NameMaxLength).IsRequired();
        builder.Property(p => p.LastName).HasMaxLength(Player.NameMaxLength).IsRequired();
        builder.Property(p => p.Position).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<Team>().WithMany().HasForeignKey(p => p.TeamId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => new { p.TeamId, p.ShirtNumber }).IsUnique();
        builder.HasIndex(p => p.LastName);
        builder.Ignore(p => p.DomainEvents);
    }
}

internal sealed class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.ToTable("Matches");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Venue).HasMaxLength(Match.VenueMaxLength);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);

        // Two FKs to Teams: SQL Server does not allow multiple cascade paths.
        builder.HasOne<Team>().WithMany().HasForeignKey(m => m.HomeTeamId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Team>().WithMany().HasForeignKey(m => m.AwayTeamId).OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(m => m.Goals).WithOne().HasForeignKey(g => g.MatchId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Goals).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(m => m.ScheduledAtUtc);
        builder.HasIndex(m => new { m.Status, m.ScheduledAtUtc });
        builder.Ignore(m => m.DomainEvents);
    }
}

internal sealed class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.ToTable("Goals");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.HasOne<Player>().WithMany().HasForeignKey(g => g.PlayerId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(g => g.PlayerId);
        builder.Ignore(g => g.DomainEvents);
    }
}

internal sealed class DomainEventLogConfiguration : IEntityTypeConfiguration<DomainEventLog>
{
    public void Configure(EntityTypeBuilder<DomainEventLog> builder)
    {
        builder.ToTable("DomainEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.EventType).HasMaxLength(200).IsRequired();
        builder.Property(e => e.TraceId).HasMaxLength(64);
    }
}

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecordEntity>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecordEntity> builder)
    {
        builder.ToTable("IdempotencyRecords");
        builder.HasKey(r => r.Key);
        builder.Property(r => r.Key).HasMaxLength(100);
        builder.Property(r => r.RequestPath).HasMaxLength(300).IsRequired();
        builder.Property(r => r.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(r => r.Location).HasMaxLength(300);
    }
}
