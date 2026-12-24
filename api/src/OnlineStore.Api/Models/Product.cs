using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Api.Models;

public class Product
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(300)]
    public string? Description { get; set; }

    [Precision(10, 2)]
    public decimal Price { get; set; }

    public int Stock { get; set; }

    [MaxLength(300)]
    public string? ImageUrl { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    /// <summary>SQL Server changes this on every update, which is how we notice two people editing at once.</summary>
    [Timestamp]
    public byte[] Version { get; set; } = [];
}
