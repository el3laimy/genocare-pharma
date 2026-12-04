using GenoCare.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Globalization;

namespace GenoCare.Infrastructure.Persistence;

public sealed class GenoCareDbContext(DbContextOptions<GenoCareDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<StockMovementRecord> StockMovements => Set<StockMovementRecord>();
    public DbSet<AuditEntryRecord> AuditEntries => Set<AuditEntryRecord>();
    public DbSet<PartyRecord> Parties => Set<PartyRecord>();
    public DbSet<PurchaseRecord> Purchases => Set<PurchaseRecord>();
    public DbSet<PurchaseLineRecord> PurchaseLines => Set<PurchaseLineRecord>();
    public DbSet<SupplierLedgerEntryRecord> SupplierLedgerEntries => Set<SupplierLedgerEntryRecord>();
    public DbSet<SalesRecord> Sales => Set<SalesRecord>();
    public DbSet<SalesLineRecord> SalesLines => Set<SalesLineRecord>();
    public DbSet<SalesAllocationRecord> SalesAllocations => Set<SalesAllocationRecord>();
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();
    public DbSet<SalesReturnRecord> SalesReturns => Set<SalesReturnRecord>();
    public DbSet<DeliveryRecord> Deliveries => Set<DeliveryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var moneyConverter = new ValueConverter<decimal, string>(
            value => value.ToString("0.##############################", CultureInfo.InvariantCulture),
            value => decimal.Parse(value, CultureInfo.InvariantCulture));

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_RetailPrice_NonNegative", "CAST(CurrentRetailPrice AS NUMERIC) >= 0");
                table.HasCheckConstraint("CK_Products_PurchasePrice_NonNegative", "CAST(CurrentPurchasePrice AS NUMERIC) >= 0");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.InternalCode).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.InternalCode).IsUnique();
            entity.Property(x => x.ArabicName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.CurrentRetailPrice).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired();
            entity.Property(x => x.CurrentPurchasePrice).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired();
            entity.Property(x => x.IsActive).IsRequired();
            entity.Ignore(x => x.SellingUnit);
        });

        modelBuilder.Entity<Batch>(entity =>
        {
            entity.ToTable("Batches", table => table.HasCheckConstraint("CK_Batches_BatchNumber_NotBlank", "length(trim(BatchNumber)) > 0"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.BatchNumber).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ExpiryDate).HasConversion<DateOnlyConverter, DateOnlyComparer>();
            entity.HasIndex(x => new { x.ProductId, x.BatchNumber }).IsUnique();
            entity.HasAlternateKey(x => new { x.ProductId, x.Id });
            entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StockMovementRecord>(entity =>
        {
            entity.ToTable("StockMovements", table =>
            {
                table.HasCheckConstraint("CK_StockMovements_Quantity_Positive", "Quantity > 0");
                table.HasCheckConstraint("CK_StockMovements_Condition_Valid", "Condition IN (1, 2, 3)");
                table.HasCheckConstraint("CK_StockMovements_Kind_Valid", "Kind IN (1, 2, 3, 4)");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceReference).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Kind).HasConversion<int>().IsRequired();
            entity.Property(x => x.Condition).HasConversion<int>().IsRequired();
            entity.Property(x => x.Direction).HasConversion<int>();
            entity.HasIndex(x => new { x.TransactionId, x.EntryIndex }).IsUnique();
            entity.HasIndex(x => new { x.BatchId, x.OccurredAt });
            entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Batch>().WithMany().HasForeignKey(x => new { x.ProductId, x.BatchId })
                .HasPrincipalKey(x => new { x.ProductId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AuditEntryRecord>(entity =>
        {
            entity.ToTable("AuditEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Actor).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Action).HasMaxLength(100).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.OccurredAt).IsRequired();
            entity.HasIndex(x => x.OccurredAt);
        });

        modelBuilder.Entity<PartyRecord>(entity =>
        {
            entity.ToTable("Parties", table =>
                table.HasCheckConstraint("CK_Parties_Kind_Valid", "Kind IN (1, 2)"));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Kind).HasConversion<int>().IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(50);
            entity.Property(x => x.OpeningBalance).HasConversion<string>().HasColumnType("TEXT").IsRequired();
            entity.Property(x => x.IsActive).IsRequired();
            entity.HasIndex(x => new { x.Kind, x.Name });
        });

        modelBuilder.Entity<PurchaseRecord>(entity =>
        {
            entity.ToTable("Purchases");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Status).HasConversion<int>().IsRequired();
            entity.Property(x => x.CreatedAt).IsRequired();
            entity.HasIndex(x => x.Reference).IsUnique();
            entity.HasOne<PartyRecord>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseLineRecord>(entity =>
        {
            entity.ToTable("PurchaseLines", table =>
            {
                table.HasCheckConstraint("CK_PurchaseLines_OrderedQuantity_Positive", "OrderedQuantity > 0");
                table.HasCheckConstraint("CK_PurchaseLines_ReceivedQuantity_Valid", "ReceivedQuantity >= 0 AND ReceivedQuantity <= OrderedQuantity");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UnitCost).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired();
            entity.HasIndex(x => x.PurchaseId);
            entity.HasOne<PurchaseRecord>().WithMany().HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SupplierLedgerEntryRecord>(entity =>
        {
            entity.ToTable("SupplierLedgerEntries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired();
            entity.Property(x => x.OccurredAt).IsRequired();
            entity.HasIndex(x => x.PurchaseId).IsUnique();
            entity.HasIndex(x => new { x.SupplierId, x.OccurredAt });
            entity.HasOne<PartyRecord>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PurchaseRecord>().WithMany().HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SalesRecord>(entity =>
        {
            entity.ToTable("Sales"); entity.HasKey(x => x.Id); entity.Property(x => x.Reference).HasMaxLength(100).IsRequired(); entity.Property(x => x.Status).HasConversion<int>().IsRequired(); entity.Property(x => x.CreatedAt).IsRequired(); entity.HasIndex(x => x.Reference).IsUnique(); entity.HasOne<PartyRecord>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SalesLineRecord>(entity =>
        {
            entity.ToTable("SalesLines"); entity.HasKey(x => x.Id); entity.Property(x => x.UnitPrice).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired(); entity.Property(x => x.Discount).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired(); entity.HasIndex(x => x.SalesId); entity.HasOne<SalesRecord>().WithMany().HasForeignKey(x => x.SalesId).OnDelete(DeleteBehavior.Cascade); entity.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SalesAllocationRecord>(entity =>
        {
            entity.ToTable("SalesAllocations"); entity.HasKey(x => x.Id); entity.HasIndex(x => new { x.SalesLineId, x.BatchId }).IsUnique(); entity.HasOne<SalesLineRecord>().WithMany().HasForeignKey(x => x.SalesLineId).OnDelete(DeleteBehavior.Cascade); entity.HasOne<Batch>().WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            entity.ToTable("Payments"); entity.HasKey(x => x.Id); entity.Property(x => x.Amount).HasConversion(moneyConverter).HasColumnType("TEXT").IsRequired(); entity.Property(x => x.Reference).HasMaxLength(100).IsRequired(); entity.Property(x => x.OccurredAt).IsRequired(); entity.HasIndex(x => x.Reference).IsUnique(); entity.HasIndex(x => new { x.CustomerId, x.OccurredAt }); entity.HasOne<PartyRecord>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<SalesReturnRecord>(entity =>
        { entity.ToTable("SalesReturns"); entity.HasKey(x => x.Id); entity.Property(x => x.Reference).HasMaxLength(100).IsRequired(); entity.HasIndex(x => x.Reference).IsUnique(); entity.HasIndex(x => new { x.SalesId, x.SalesLineId }); entity.HasOne<SalesRecord>().WithMany().HasForeignKey(x => x.SalesId).OnDelete(DeleteBehavior.Cascade); entity.HasOne<SalesLineRecord>().WithMany().HasForeignKey(x => x.SalesLineId).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<DeliveryRecord>(entity =>
        { entity.ToTable("Deliveries"); entity.HasKey(x => x.Id); entity.Property(x => x.Status).HasConversion<int>().IsRequired(); entity.Property(x => x.Representative).HasMaxLength(200); entity.Property(x => x.UpdatedAt).IsRequired(); entity.HasIndex(x => x.SalesId).IsUnique(); entity.HasOne<SalesRecord>().WithMany().HasForeignKey(x => x.SalesId).OnDelete(DeleteBehavior.Cascade); });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnsureMovementAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnsureMovementAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnsureMovementAppendOnly()
    {
        if (ChangeTracker.Entries<StockMovementRecord>().Any(entry =>
            entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Stock movements are append-only and cannot be updated or deleted.");
    }
}

internal sealed class DateOnlyConverter : ValueConverter<DateOnly, string>
{
    public DateOnlyConverter() : base(
        value => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        value => DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture)) { }
}

internal sealed class DateOnlyComparer : ValueComparer<DateOnly>
{
    public DateOnlyComparer() : base((a, b) => a == b, value => value.GetHashCode(), value => value) { }
}
