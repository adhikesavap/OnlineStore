using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Api.Models;

public class Order
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTimeOffset PlacedAt { get; set; }

    [MaxLength(300)]
    public required string DeliveryAddress { get; set; }

    [MaxLength(20)]
    public required string Phone { get; set; }

    [Precision(12, 2)]
    public decimal Total { get; set; }

    public List<OrderLine> Lines { get; } = [];
}

/// <summary>
/// Keeps its own copy of the name and price. An old order has to show what
/// the customer agreed to, even after the product changes or is deleted.
/// </summary>
public class OrderLine
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    /// <summary>Null once the product has been deleted.</summary>
    public int? ProductId { get; set; }
    public Product? Product { get; set; }

    [MaxLength(100)]
    public required string ProductName { get; set; }

    [Precision(10, 2)]
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }
}
