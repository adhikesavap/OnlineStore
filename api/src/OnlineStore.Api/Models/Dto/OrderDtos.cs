using System.ComponentModel.DataAnnotations;

namespace OnlineStore.Api.Models.Dto;

/// <param name="ExpectedTotal">
/// The total the customer saw. The server works out its own, and refuses the order if they differ.
/// </param>
public record PlaceOrderRequest(
    [Required, StringLength(300, MinimumLength = 10)] string DeliveryAddress,
    [Required, RegularExpression(@"^\+?[0-9 \-]{8,20}$", ErrorMessage = "Enter a phone number using digits only.")]
    string Phone,
    [Required, MinLength(1), MaxLength(50)] IReadOnlyList<PlaceOrderLine> Lines,
    [Range(0.01, 1_000_000_000)] decimal ExpectedTotal);

public record PlaceOrderLine(int ProductId, [Range(1, 99)] int Quantity);

public record OrderDto(
    int Id,
    DateTimeOffset PlacedAt,
    string DeliveryAddress,
    string Phone,
    decimal Total,
    IReadOnlyList<OrderLineDto> Lines);

public record OrderLineDto(int? ProductId, string ProductName, decimal UnitPrice, int Quantity);

public class PageQuery
{
    [Range(1, 10_000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
