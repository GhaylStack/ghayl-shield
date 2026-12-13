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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        var entry = modelBuilder.Entity<Entry>();
        entry.ToTable("Records");
        entry.HasKey(row => row.Id);
        entry.Property(row => row.Code).HasMaxLength(64);
        entry.Property(row => row.Version).IsConcurrencyToken();
        entry.Property(row => row.Payload).HasColumnType("jsonb");
        entry.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class Entry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string TenantId { get; init; }
    public required string Code { get; init; }
    public int Version { get; set; }
    public required string Payload { get; set; }
}
