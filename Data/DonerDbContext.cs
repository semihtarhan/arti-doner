using ArtiDoner.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Data;

public class DonerDbContext(DbContextOptions<DonerDbContext> options) : DbContext(options)
{
    public DbSet<ShopStatus> ShopStatuses => Set<ShopStatus>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<Ingredient> Ingredients => Set<Ingredient>();

    public DbSet<MenuItemIngredient> MenuItemIngredients => Set<MenuItemIngredient>();

    public DbSet<PickupOrder> PickupOrders => Set<PickupOrder>();

    public DbSet<PickupOrderItem> PickupOrderItems => Set<PickupOrderItem>();

    public DbSet<OrderVerificationCode> OrderVerificationCodes => Set<OrderVerificationCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ShopStatus>(entity =>
        {
            entity.ToTable("ShopStatuses");
            entity.Property(x => x.DonerStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.CrowdStatus).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.ToTable("MenuItems");
            entity.Property(x => x.BasePrice).HasPrecision(10, 2);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.HasIndex(x => new { x.Category, x.IsAvailable });
        });

        modelBuilder.Entity<Ingredient>(entity =>
        {
            entity.ToTable("Ingredients");
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<MenuItemIngredient>(entity =>
        {
            entity.ToTable("MenuItemIngredients");
            entity.HasIndex(x => new { x.MenuItemId, x.IngredientId }).IsUnique();

            entity.HasOne(x => x.MenuItem)
                .WithMany(x => x.Ingredients)
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Ingredient)
                .WithMany(x => x.MenuItems)
                .HasForeignKey(x => x.IngredientId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PickupOrder>(entity =>
        {
            entity.ToTable("PickupOrders");
            entity.Property(x => x.OrderType).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(x => x.TotalPrice).HasPrecision(10, 2);
            entity.Property(x => x.KvkkVersion).HasMaxLength(40);
            entity.Property(x => x.KvkkIpHash).HasMaxLength(64);
            entity.HasIndex(x => x.OrderCode).IsUnique();
            entity.HasIndex(x => x.CustomerEmail);
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.HasIndex(x => new { x.IsEmailVerified, x.AnonymizedAt, x.CreatedAt });
        });

        modelBuilder.Entity<PickupOrderItem>(entity =>
        {
            entity.ToTable("PickupOrderItems");
            entity.Property(x => x.LineTotal).HasPrecision(10, 2);

            entity.HasOne(x => x.PickupOrder)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.PickupOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.MenuItem)
                .WithMany()
                .HasForeignKey(x => x.MenuItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<OrderVerificationCode>(entity =>
        {
            entity.ToTable("OrderVerificationCodes");

            entity.HasOne(x => x.PickupOrder)
                .WithMany(x => x.VerificationCodes)
                .HasForeignKey(x => x.PickupOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.PickupOrderId, x.IsUsed });
        });
    }
}
