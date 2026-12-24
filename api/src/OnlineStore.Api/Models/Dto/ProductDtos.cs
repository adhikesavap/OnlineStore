using System.ComponentModel.DataAnnotations;

namespace OnlineStore.Api.Models.Dto;

public record ProductDto(
    int Id,
    string Name,
    string? Description,
    decimal Price,
    int Stock,
    string? ImageUrl,
    int CategoryId,
    string CategoryName,
    byte[] Version);

/// <param name="Version">Needed when editing: send back the one you were given with the product.</param>
public record SaveProductRequest(
    [Required, StringLength(100)] string Name,
    [StringLength(300)] string? Description,
    [Range(0.01, 9_999_999)] decimal Price,
    [Range(0, 100_000)] int Stock,
    [StringLength(300), RegularExpression("^(/|https://).*", ErrorMessage = "The picture must start with / or https://")]
    string? ImageUrl,
    int CategoryId,
    byte[]? Version = null);

public enum ProductSort { Name, PriceLowToHigh, PriceHighToLow, Newest }

public class ProductQuery
{
    [StringLength(100)]
    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    /// <summary>Only these products. The cart uses it to get today's prices and stock.</summary>
    [MaxLength(100)]
    public int[]? Ids { get; set; }

    [EnumDataType(typeof(ProductSort))]
    public ProductSort Sort { get; set; } = ProductSort.Name;

    [Range(1, 10_000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 12;
}
