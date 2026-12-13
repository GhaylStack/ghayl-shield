using Finbuckle.MultiTenant.Abstractions;
using GhaylShield.Framework.Persistence.Context;
using GhaylShield.Framework.Shared.Multitenancy;
using GhaylShield.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GhaylShield.Modules.Shield.Data;

public sealed class ShieldDbContext : BaseDbContext
{
    public const string Schema = "shield";

    public ShieldDbContext(
        IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
        DbContextOptions<ShieldDbContext> options,
        IOptions<DatabaseOptions> settings,
        IHostEnvironment environment) : base(multiTenantContextAccessor, options, settings, environment) { }

    internal DbSet<Entry> Entries => Set<Entry>();

    internal DbSet<Risk> Risks => Set<Risk>();
    internal DbSet<Activity> Activities => Set<Activity>();
    internal DbSet<Download> Downloads => Set<Download>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        var entry = modelBuilder.Entity<Entry>();
        entry.ToTable("Records");
        entry.HasKey(row => row.Id);
        entry.Property(row => row.Code).HasMaxLength(64);
        entry.Property(row => row.RiskCode).HasMaxLength(64);
        entry.HasIndex(row => new { row.TenantId, row.UnitId, row.RiskCode });
        entry.Property(row => row.Version).IsConcurrencyToken();
        entry.Property(row => row.Payload).HasColumnType("jsonb");
        entry.HasIndex(row => new { row.TenantId, row.UnitId, row.Code }).IsUnique();
        var risk = modelBuilder.Entity<Risk>();
        risk.ToTable("Risks");
        risk.HasKey(x => new { x.TenantId, x.UnitId, x.RiskCode });
        risk.Property(x => x.RiskCode).HasMaxLength(64);
        entry.HasOne(x => x.Risk).WithMany().HasForeignKey(x => new { x.TenantId, x.UnitId, x.RiskCode })
            .OnDelete(DeleteBehavior.Restrict);
        var log = modelBuilder.Entity<Activity>();
        log.ToTable("Activity");
        log.HasKey(x => new { x.EntryId, x.Revision });
        log.HasOne<Entry>().WithMany().HasForeignKey(x => x.EntryId).OnDelete(DeleteBehavior.Restrict);
        log.Property(x => x.Payload).HasColumnType("jsonb");
        modelBuilder.Entity<Download>().ToTable("Downloads");
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class Entry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string TenantId { get; init; }
    public required Guid UnitId { get; init; }
    public Risk Risk { get; set; } = null!;
    public Guid Owner { get; set; }
    public required string Status { get; set; }
    public DateOnly? ReviewDue { get; set; }
    public DateOnly? TaskDue { get; set; }
    public required string RiskCode { get; init; }
    public required string Code { get; init; }
    public int Version { get; set; }
    public required string Payload { get; set; }
}

internal sealed class Risk
{
    public required string TenantId { get; init; }
    public required Guid UnitId { get; init; }
    public required string RiskCode { get; init; }
    public required string Title { get; init; }
    public required string PrimaryCode { get; init; }
    public DateOnly? AcceptedUntil { get; set; }
}

internal sealed class Activity
{
    public required string TenantId { get; init; }
    public Guid EntryId { get; init; }
    public int Revision { get; init; }
    public required string Payload { get; init; }
}

internal sealed class Download
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string TenantId { get; init; }
    public Guid Actor { get; init; }
    public DateTimeOffset At { get; init; }
    public int Rows { get; init; }
    public required string Filters { get; init; }
}
