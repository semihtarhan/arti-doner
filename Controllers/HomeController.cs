using ArtiDoner.Data;
using ArtiDoner.Models;
using ArtiDoner.Models.Entities;
using ArtiDoner.Models.Enums;
using ArtiDoner.Models.ViewModels;
using ArtiDoner.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArtiDoner.Controllers;

public class HomeController(
    DonerDbContext db,
    CartService cart,
    ShopStateService shopState,
    Microsoft.Extensions.Options.IOptions<ArtiDoner.Options.VerificationOptions> verificationOptions) : Controller
{
    public async Task<IActionResult> Index(string? kategori, CancellationToken cancellationToken)
    {
        var state = await shopState.GetAsync(cancellationToken);
        var now = ShopHours.UtcNow;

        var items = await db.MenuItems
            .AsNoTracking()
            .Include(x => x.Ingredients)
            .ThenInclude(x => x.Ingredient)
            .Where(x => x.IsAvailable)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var categories = items
            .GroupBy(x => x.Category)
            .OrderBy(g => MenuCategories.IndexOf(g.Key))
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
            OrdersClosed = state.OrdersClosed,
            ClosedReason = state.ClosedReason,
            VerificationEnabled = verificationOptions.Value.Enabled,
            IsOpenNow = state.IsOpenNow,
            TodayHours = ShopHours.TodayHoursText(now),
            DonerStatus = state.DonerStatus,
            DonerStatusImage = state.DonerStatus switch
            {
                DonerStatus.AzKaldi => "azkaldi.svg",
                DonerStatus.Tukendi => "tukendi.svg",
                _ => "bol.svg"
            },
            DonerStatusText = state.DonerStatus.GetDescription(),
            DonerStatusTone = state.DonerStatus.Tone(),
            CrowdStatusText = state.CrowdStatus.GetDescription(),
            CrowdStatusTone = state.CrowdStatus.Tone(),
            CrowdStatusImage = state.CrowdStatus switch
            {
                CrowdStatus.OrtaYogun => "crowd-orta.svg",
                CrowdStatus.CokYogun => "crowd-cok.svg",
                _ => "crowd-sakin.svg"
            },
            StatusUpdatedAt = state.UpdatedAt,
            Categories = categories,
            CartCount = cart.Count
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult Kvkk() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? statusCode = null)
    {
        return View(new Models.ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = statusCode ?? 500
        });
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
