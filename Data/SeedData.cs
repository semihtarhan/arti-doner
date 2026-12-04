using ArtiDoner.Models.Entities;
using ArtiDoner.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Data;

public static class SeedData
{
    private static readonly string[] SandwichIngredients = ["Patates", "Domates", "Turşu"];
    private static readonly string[] PlateIngredients = ["Patates", "Domates"];
    private static readonly string[] OptionalIngredients = ["Soğan", "Marul", "Mayonez", "Ketçap", "Acı Sos"];

    private sealed record SeedMenuItem(
        string Name,
        string Category,
        decimal Price,
        string Description,
        string[] DefaultIngredients);

    private static readonly SeedMenuItem[] Menu =
    [
        new("Döner Sandviç", "Döner", 90m,
            "İnce dilimlenmiş tavuk döner; patates, domates ve turşuyla sıcak sandviç ekmeğinde.",
            SandwichIngredients),
        new("Döner Tombik", "Döner", 100m,
            "Tombik ekmeğinde bol tavuk döner; patates, domates ve turşu.",
            SandwichIngredients),
        new("Döner Dürüm", "Döner", 110m,
            "Lavaşa sarılı tavuk döner; patates, domates ve turşu.",
            SandwichIngredients),
        new("Sandviç Menü", "Menü", 170m,
            "Döner sandviç, patates kızartması ve küçük ayran.",
            SandwichIngredients),
        new("Tombik Menü", "Menü", 180m,
            "Döner tombik, patates kızartması ve küçük ayran.",
            SandwichIngredients),
        new("Dürüm Menü", "Menü", 190m,
            "Döner dürüm, patates kızartması ve küçük ayran.",
            SandwichIngredients),
        new("Artı Spesiyal", "Tabak", 190m,
            "Porsiyon tavuk döner, patates kızartması ve domatesle servis edilir.",
            PlateIngredients),
        new("Çıtır Tabak", "Tabak", 150m,
            "Soğan halkası, patates kızartması ve çıtır tavuk topları.",
            []),
        new("Mercimek Çorbası", "Çorba", 90m,
            "Geleneksel mercimek çorbası; limon ve kızarmış ekmekle servis edilir.",
            []),
        new("Patates Kızartması", "Yan Ürün", 80m,
            "Çıtır çıtır, sıcak servis edilen patates kızartması.",
            []),
        new("Soğan Halkası", "Yan Ürün", 80m,
            "Çıtır kaplamalı soğan halkaları.",
            []),
        new("Çıtır Top", "Yan Ürün", 80m,
            "Çıtır tavuk topları.",
            []),
        new("Kola", "İçecek", 50m, "Kutu kola.", []),
        new("Sarıyer Portakal", "İçecek", 50m, "Sarıyer portakal gazozu.", []),
        new("Şalgam", "İçecek", 50m, "Acılı şalgam suyu.", []),
        new("Soda Çeşitleri", "İçecek", 25m, "Sade veya meyveli soda.", []),
        new("Su", "İçecek", 15m, "0,5 L su.", []),
        new("Capri Sun", "İçecek", 35m, "Meyve suyu.", []),
        new("Küçük Ayran", "İçecek", 25m, "Küçük boy ayran.", []),
        new("Büyük Ayran", "İçecek", 40m, "Büyük boy ayran.", []),
        new("Gazoz", "İçecek", 40m, "Sade gazoz.", []),
        new("Şişe Kola", "İçecek", 40m, "Cam şişe kola.", []),
        new("Didi Soğuk Çay", "İçecek", 50m, "Soğuk çay.", [])
    ];

    public static async Task InitializeAsync(DonerDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        await SeedShopStatusAsync(db, cancellationToken);
        var catalog = await EnsureIngredientCatalogAsync(db, cancellationToken);
        await SeedMenuAsync(db, catalog, cancellationToken);
    }

    private static async Task SeedShopStatusAsync(DonerDbContext db, CancellationToken cancellationToken)
    {
        if (await db.ShopStatuses.AnyAsync(cancellationToken))
        {
            return;
        }

        db.ShopStatuses.Add(new ShopStatus
        {
            Id = 1,
            DonerStatus = DonerStatus.Bol,
            CrowdStatus = CrowdStatus.Sakin,
            UpdatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Dictionary<string, Ingredient>> EnsureIngredientCatalogAsync(
        DonerDbContext db,
        CancellationToken cancellationToken)
    {
        var names = SandwichIngredients
            .Concat(PlateIngredients)
            .Concat(OptionalIngredients)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var catalog = await db.Ingredients
            .ToDictionaryAsync(x => x.Name, StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var name in names)
        {
            if (catalog.ContainsKey(name))
            {
                continue;
            }

            var ingredient = new Ingredient { Name = name };
            db.Ingredients.Add(ingredient);
            catalog[name] = ingredient;
        }

        await db.SaveChangesAsync(cancellationToken);
        return catalog;
    }

    private static async Task SeedMenuAsync(
        DonerDbContext db,
        Dictionary<string, Ingredient> catalog,
        CancellationToken cancellationToken)
    {
        if (await db.MenuItems.AnyAsync(cancellationToken))
        {
            return;
        }

        foreach (var seed in Menu)
        {
            var menuItem = new MenuItem
            {
                Name = seed.Name,
                Category = seed.Category,
                BasePrice = seed.Price,
                Description = seed.Description,
                IsAvailable = true
            };

            foreach (var ingredientName in seed.DefaultIngredients)
            {
                menuItem.Ingredients.Add(new MenuItemIngredient
                {
                    IngredientId = catalog[ingredientName].Id,
                    IsDefaultIncluded = true
                });
            }

            if (seed.DefaultIngredients.Length > 0)
            {
                foreach (var ingredientName in OptionalIngredients)
                {
                    menuItem.Ingredients.Add(new MenuItemIngredient
                    {
                        IngredientId = catalog[ingredientName].Id,
                        IsDefaultIncluded = false
                    });
                }
            }

            db.MenuItems.Add(menuItem);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
