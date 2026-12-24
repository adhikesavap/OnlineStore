using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineStore.Api.Models.Dto;
using OnlineStore.Api.Services;

namespace OnlineStore.Api.Controllers;

/// <summary>The signed-in customer's own orders. Nobody can see anyone else's.</summary>
[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(OrderService orders) : ControllerBase
{
    // From the signed token, never from the request, so it can't be faked.
    private int UserId =>
        int.Parse(User.FindFirstValue(TokenService.UserIdClaim)!, CultureInfo.InvariantCulture);

    [HttpPost]
    [ProducesResponseType<OrderDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDto>> Place(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orders.PlaceAsync(UserId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    [HttpGet]
    public Task<PagedResult<OrderDto>> List([FromQuery] PageQuery query, CancellationToken cancellationToken) =>
        orders.ListAsync(UserId, query, cancellationToken);

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> Get(int id, CancellationToken cancellationToken) =>
        await orders.GetAsync(UserId, id, cancellationToken) is { } order ? order : NotFound();
}
