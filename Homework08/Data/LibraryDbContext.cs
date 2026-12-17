using Homework08.Models;
using Microsoft.EntityFrameworkCore;

namespace Homework08.Data;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Book>().Property(x => x.Title).HasMaxLength(200);
        model.Entity<Book>().Property(x => x.Author).HasMaxLength(200);
        model.Entity<Book>().Property(x => x.Description).HasMaxLength(4000);
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var item in ChangeTracker.Entries<Book>().Where(x => x.State is EntityState.Added or EntityState.Modified))
            item.Entity.SearchKey = (item.Entity.Title + " " + item.Entity.Author).ToUpperInvariant();
        return base.SaveChangesAsync(ct);
    }
}
