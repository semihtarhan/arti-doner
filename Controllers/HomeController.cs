using ArtiDoner.Data;
using ArtiDoner.Models.Entities;
using ArtiDoner.Models.Enums;
using ArtiDoner.Models.ViewModels;
using ArtiDoner.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Controllers;

public class HomeController(DonerDbContext db, CartService cart) : Controller
{
    private static readonly string[] CategoryOrder = ["Döner", "Menü", "Tabak", "Çorba", "Yan Ürün", "İçecek"];

    public async Task<IActionResult> Index(string? kategori, CancellationToken cancellationToken)
    {
        var status = await db.ShopStatuses
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken) ?? new ShopStatus();

        var items = await db.MenuItems
            .AsNoTracking()
            .Include(x => x.Ingredients)
            .ThenInclude(x => x.Ingredient)
            .Where(x => x.IsAvailable)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var categories = items
            .GroupBy(x => x.Category)
            .OrderBy(g => Array.IndexOf(CategoryOrder, g.Key) is var index && index >= 0
                ? index
                : CategoryOrder.Length)
            .Select(g => (
                Category: g.Key,
                Items: (IReadOnlyList<MenuItemCard>)g
                    .Select(ToCard)
                    .ToList()))
            .ToList();

        var requested = categories.FirstOrDefault(x =>
            string.Equals(x.Category, kategori, StringComparison.OrdinalIgnoreCase));

        var activeCategory = string.IsNullOrWhiteSpace(requested.Category)
            ? HomeViewModel.AllCategories
            : requested.Category;

        var model = new HomeViewModel
        {
            ActiveCategory = activeCategory,
            OrdersClosed = status.DonerStatus == DonerStatus.Tukendi,
            DonerStatus = status.DonerStatus,
            DonerStatusImage = status.DonerStatus switch
            {
                DonerStatus.AzKaldi => "azkaldi.svg",
                DonerStatus.Tukendi => "tukendi.svg",
                _ => "bol.svg"
            },
            DonerStatusText = status.DonerStatus.GetDescription(),
            DonerStatusTone = status.DonerStatus.Tone(),
            CrowdStatusText = status.CrowdStatus.GetDescription(),
            CrowdStatusTone = status.CrowdStatus.Tone(),
            StatusUpdatedAt = status.UpdatedAt,
            Categories = categories,
            CartCount = cart.Count
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new Models.ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private static MenuItemCard ToCard(MenuItem item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Category = item.Category,
        BasePrice = item.BasePrice,
        Description = item.Description,
        Ingredients = item.Ingredients
            .OrderByDescending(x => x.IsDefaultIncluded)
            .ThenBy(x => x.Ingredient.Name)
            .Select(x => new IngredientOption
            {
                Id = x.IngredientId,
                Name = x.Ingredient.Name,
                IsDefault = x.IsDefaultIncluded
            })
            .ToList()
    };
}
