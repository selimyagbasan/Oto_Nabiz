using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OtoNabiz.Core;

namespace OtoNabiz.Data;

/// <summary>Personel hesabı. Identity kullanıcısına aktif/pasif bilgisi eklenir.</summary>
public class AppUser : IdentityUser
{
    public bool Active { get; set; } = true;
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    private const int DefaultTextLength = 4000;

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<WorkOrder> Orders => Set<WorkOrder>();
    public DbSet<ServisKalemi> Lines => Set<ServisKalemi>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<MaintenancePlan> Maintenance => Set<MaintenancePlan>();

    /// <summary>Bu bağlam üzerinde çalışan generic depo döndürür (Unit of Work + Repository).</summary>
    public IRepository<T> Repository<T>() where T : Entity => new EfRepository<T>(this);

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        ConfigureInheritance(b);
        ConfigureIndexes(b);
        ConfigureConventions(b);
        ConfigureConstraints(b);
    }

    /// <summary>Parça ve işçilik kalemleri tek tabloda, "Kind" sütunuyla ayrılır (TPH kalıtım eşlemesi).</summary>
    private static void ConfigureInheritance(ModelBuilder b)
    {
        b.Entity<ServisKalemi>()
            .HasDiscriminator<string>("Kind")
            .HasValue<ParcaKalemi>("Part")
            .HasValue<IscilikKalemi>("Labor");
        b.Entity<WorkOrder>()
            .HasMany(x => x.Lines)
            .WithOne(x => x.WorkOrder)
            .HasForeignKey(x => x.WorkOrderId);
        b.Entity<WorkOrder>().Ignore(x => x.Total);
    }

    private static void ConfigureIndexes(ModelBuilder b)
    {
        b.Entity<Vehicle>().HasIndex(x => x.Plate).IsUnique();
        b.Entity<Part>().HasIndex(x => x.Code).IsUnique();
        b.Entity<StockMovement>().HasIndex(x => x.RequestId).IsUnique();
    }

    /// <summary>Tüm kayıtlarda sürüm alanı eşzamanlılık belirtecidir; ilişkiler kademeli silinmez.</summary>
    private static void ConfigureConventions(ModelBuilder b)
    {
        foreach (var type in b.Model.GetEntityTypes())
        {
            if (typeof(Entity).IsAssignableFrom(type.ClrType))
            {
                b.Entity(type.ClrType).Property(nameof(Entity.Version)).IsConcurrencyToken();
                foreach (var property in type.GetProperties())
                {
                    if (property.ClrType == typeof(string)) property.SetMaxLength(DefaultTextLength);
                    if (property.ClrType == typeof(decimal))
                    {
                        property.SetPrecision(18);
                        property.SetScale(3);
                    }
                }
            }
            foreach (var fk in type.GetForeignKeys()) fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private static void ConfigureConstraints(ModelBuilder b)
    {
        b.Entity<Vehicle>().Property(x => x.Plate).HasMaxLength(20);
        b.Entity<Part>().Property(x => x.Code).HasMaxLength(50);
        b.Entity<Part>().ToTable(t => t.HasCheckConstraint("CK_Part_Stock", "[Stock] >= 0"));
        b.Entity<ServisKalemi>().ToTable(t => t.HasCheckConstraint("CK_Line_Amounts", "[Quantity] > 0 AND [UnitPrice] >= 0"));
    }

    /// <summary>Değişen her kaydın sürümünü yeniler.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<Entity>().Where(x => x.State == EntityState.Modified))
            entry.Entity.Version = Guid.NewGuid();
        return base.SaveChangesAsync(ct);
    }
}
