using ArtiDoner.Models.Enums;

namespace ArtiDoner.Models.ViewModels.Admin;

public sealed class AdminOrderRow
{
    public int Id { get; init; }

    public string OrderCode { get; init; } = string.Empty;

    public string CustomerName { get; init; } = string.Empty;

    public string CustomerEmail { get; init; } = string.Empty;

    public string? CustomerNote { get; init; }

    public decimal Total { get; init; }

    public DateTime CreatedAt { get; init; }

    public OrderStatus Status { get; init; }

    public int ItemCount { get; init; }

    public int? TableNumber { get; init; }

    public int? GuestCount { get; init; }

    public DateTime? KvkkAcceptedAt { get; init; }

    public string? KvkkVersion { get; init; }

    public IReadOnlyList<AdminOrderItemRow> Items { get; init; } = [];
}

public sealed class AdminOrderItemRow
{
    public string Name { get; init; } = string.Empty;

    public int Quantity { get; init; }

    public decimal LineTotal { get; init; }

    public string Summary { get; init; } = string.Empty;
}

public sealed class AdminOrdersViewModel
{
    public IReadOnlyList<AdminOrderRow> Orders { get; init; } = [];

    public OrderStatus? StatusFilter { get; init; }

    public int TotalToday { get; init; }

    public decimal RevenueToday { get; init; }
}

public sealed class AdminDashboardViewModel
{
    public string DisplayName { get; init; } = "Esnaf";

    public DonerStatus DonerStatus { get; init; }

    public CrowdStatus CrowdStatus { get; init; }

    public DateTime StatusUpdatedAt { get; init; }

    public int PendingCount { get; init; }

    public int ActiveCount { get; init; }

    public int DeliveredToday { get; init; }

    public decimal RevenueToday { get; init; }

    public IReadOnlyList<AdminOrderRow> RecentOrders { get; init; } = [];
}

public sealed class AdminShopStatusViewModel
{
    public DonerStatus DonerStatus { get; init; }

    public CrowdStatus CrowdStatus { get; init; }

    public DateTime UpdatedAt { get; init; }
}
