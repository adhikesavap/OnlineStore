using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OnlineStore.Api.Data;
using OnlineStore.Api.Errors;
using OnlineStore.Api.Models;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Services;

public class OrderService(ApplicationDbContext db, TimeProvider clock)
{
    private static readonly Expression<Func<Order, OrderDto>> ToDto = o => new OrderDto(
        o.Id, o.PlacedAt, o.DeliveryAddress, o.Phone, o.Total,
        o.Lines.OrderBy(l => l.Id)
            .Select(l => new OrderLineDto(l.ProductId, l.ProductName, l.UnitPrice, l.Quantity))
            .ToList());

    /// <summary>
    /// Takes the stock and saves the order together. If anything is wrong with any
    /// line, the transaction rolls back and nothing has changed.
    /// </summary>
    public async Task<OrderDto> PlaceAsync(int userId, PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        // Every order goes through its products in the same sequence. Otherwise two
        // orders for the same two products could each hold the one the other needs.
        var wanted = request.Lines
            .GroupBy(line => line.ProductId)
            .Select(group => (ProductId: group.Key, Quantity: group.Sum(line => line.Quantity)))
            .OrderBy(line => line.ProductId)
            .ToList();

        var order = new Order
        {
            UserId = userId,
            PlacedAt = clock.GetUtcNow(),
            DeliveryAddress = request.DeliveryAddress.Trim(),
            Phone = request.Phone.Trim()
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var (productId, quantity) in wanted)
            order.Lines.Add(await TakeStockAsync(productId, quantity, cancellationToken));

        order.Total = order.Lines.Sum(line => line.UnitPrice * line.Quantity);
        if (order.Total != request.ExpectedTotal)
            throw RuleViolationException.Conflict("A price has changed. Check the new total and order again.");

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return (await GetAsync(userId, order.Id, cancellationToken))!;
    }

    public async Task<PagedResult<OrderDto>> ListAsync(int userId, PageQuery query, CancellationToken cancellationToken)
    {
        var orders = db.Orders.Where(o => o.UserId == userId);
        var total = await orders.CountAsync(cancellationToken);
        var items = await orders
            .OrderByDescending(o => o.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ToDto)
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderDto>(items, total, query.Page, query.PageSize);
    }

    /// <returns>Null when there is no such order, or it belongs to someone else.</returns>
    public Task<OrderDto?> GetAsync(int userId, int orderId, CancellationToken cancellationToken) =>
        db.Orders
            .Where(o => o.Id == orderId && o.UserId == userId)
            .Select(ToDto)
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<OrderLine> TakeStockAsync(int productId, int quantity, CancellationToken cancellationToken)
    {
        // One UPDATE both checks the stock and takes it. Reading it first and saving
        // it back would let two people buy the last one.
        var updated = await db.Products
            .Where(p => p.Id == productId && p.Stock >= quantity)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Stock, p => p.Stock - quantity), cancellationToken);

        var product = await db.Products
            .Where(p => p.Id == productId)
            .Select(p => new { p.Name, p.Price, p.Stock })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw RuleViolationException.Conflict("Something in your cart is no longer sold. Remove it and try again.");

        if (updated == 0)
        {
            throw RuleViolationException.Conflict(product.Stock == 0
                ? $"{product.Name} is sold out."
                : $"Only {product.Stock} of {product.Name} left.");
        }

        return new OrderLine
        {
            ProductId = productId,
            ProductName = product.Name,
            UnitPrice = product.Price,
            Quantity = quantity
        };
    }
}
