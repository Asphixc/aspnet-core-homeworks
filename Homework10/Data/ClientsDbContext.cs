using Homework10.Models;
using Microsoft.EntityFrameworkCore;
namespace Homework10.Data;

public sealed class ClientsDbContext(DbContextOptions<ClientsDbContext> options) : DbContext(options)
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Founder> Founders => Set<Founder>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Client>(e =>
        {
            e.Property(x => x.Inn).HasMaxLength(12).IsRequired();
            e.Property(x => x.Name).HasMaxLength(300).IsRequired();
            e.HasIndex(x => x.Inn).IsUnique();
            e.HasMany(x => x.Founders).WithMany(x => x.Clients).UsingEntity("ClientFounders");
            e.ToTable(t => t.HasCheckConstraint("CK_Client_Type", "[Type] IN (1, 2)"));
        });
        model.Entity<Founder>(e =>
        {
            e.Property(x => x.Inn).HasMaxLength(12).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(300).IsRequired();
            e.HasIndex(x => x.Inn).IsUnique();
        });
    }
}
