using Microsoft.EntityFrameworkCore;

namespace InMemoryMediator.Items;

public class Item
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
}

public class ItemsDbContext(DbContextOptions<ItemsDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Your normal EF Core mapping
        modelBuilder.Entity<Item>(map =>
        {
            map.ToTable("items");
            map.HasKey(x => x.Id);
            map.Property(x => x.Name);
        });
    }
}
