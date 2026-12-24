using System.Net;
using System.Net.Http.Json;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Tests;

public class OrderTests(StoreApp app)
{
    private static PlaceOrderRequest Order(decimal expectedTotal, params (int ProductId, int Quantity)[] lines) =>
        new("12 Lake Road, Hyderabad", "+91 90000 00000",
            lines.Select(line => new PlaceOrderLine(line.ProductId, line.Quantity)).ToList(), expectedTotal);

    private async Task<int> StockOfAsync(int productId)
    {
        using var client = app.CreateClient();
        return (await client.GetFromJsonAsync<ProductDto>($"/api/products/{productId}"))!.Stock;
    }

    [Fact]
    public async Task An_order_takes_the_stock_and_saves_todays_prices()
    {
        var shirt = await app.AddProductAsync(price: 499.50m, stock: 5);
        var shoes = await app.AddProductAsync(price: 2_999, stock: 5);
        using var customer = await app.SignInAsNewCustomerAsync();

        var response = await customer.PostAsJsonAsync("/api/orders", Order(3_998, (shirt.Id, 2), (shoes.Id, 1)));

        var order = await response.ReadAsync<OrderDto>();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(3_998, order.Total);
        Assert.Equal(
            [new OrderLineDto(shirt.Id, shirt.Name, 499.50m, 2), new OrderLineDto(shoes.Id, shoes.Name, 2_999, 1)],
            order.Lines);
        Assert.Equal(3, await StockOfAsync(shirt.Id));
        Assert.Equal(4, await StockOfAsync(shoes.Id));

        var saved = await customer.GetFromJsonAsync<OrderDto>(response.Headers.Location);
        Assert.Equal(order.Total, saved!.Total);
    }

    [Fact]
    public async Task If_one_product_is_short_nothing_is_ordered()
    {
        var plenty = await app.AddProductAsync(price: 10, stock: 5);
        var scarce = await app.AddProductAsync(price: 10, stock: 1);
        using var customer = await app.SignInAsNewCustomerAsync();

        var response = await customer.PostAsJsonAsync("/api/orders", Order(40, (plenty.Id, 2), (scarce.Id, 2)));

        var problem = await response.AssertProblemAsync(HttpStatusCode.Conflict);
        Assert.Equal($"Only 1 of {scarce.Name} left.", problem.Detail);
        Assert.Equal(5, await StockOfAsync(plenty.Id));
        Assert.Equal(0, (await customer.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders"))!.Total);
    }

    [Fact]
    public async Task Repeating_a_product_does_not_get_around_the_stock_check()
    {
        var product = await app.AddProductAsync(price: 10, stock: 3);
        using var customer = await app.SignInAsNewCustomerAsync();

        var response = await customer.PostAsJsonAsync("/api/orders", Order(40, (product.Id, 2), (product.Id, 2)));

        await response.AssertProblemAsync(HttpStatusCode.Conflict);
        Assert.Equal(3, await StockOfAsync(product.Id));
    }

    [Fact]
    public async Task An_order_is_refused_if_the_customer_saw_a_different_price()
    {
        var product = await app.AddProductAsync(price: 150, stock: 5);
        using var customer = await app.SignInAsNewCustomerAsync();

        var response = await customer.PostAsJsonAsync("/api/orders", Order(100, (product.Id, 1)));

        var problem = await response.AssertProblemAsync(HttpStatusCode.Conflict);
        Assert.Equal("A price has changed. Check the new total and order again.", problem.Detail);
        Assert.Equal(5, await StockOfAsync(product.Id));
    }

    [Fact]
    public async Task Customers_racing_for_the_last_items_never_oversell()
    {
        const int stock = 3, buyers = 12;
        var product = await app.AddProductAsync(price: 10, stock: stock);
        var customers = await Task.WhenAll(Enumerable.Range(0, buyers).Select(_ => app.SignInAsNewCustomerAsync()));

        var responses = await Task.WhenAll(
            customers.Select(customer => customer.PostAsJsonAsync("/api/orders", Order(10, (product.Id, 1)))));

        Assert.Equal(stock, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(buyers - stock, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0, await StockOfAsync(product.Id));
    }

    [Fact]
    public async Task Orders_for_the_same_products_in_opposite_order_do_not_block_each_other()
    {
        const int buyers = 20;
        var first = await app.AddProductAsync(price: 10, stock: 100);
        var second = await app.AddProductAsync(price: 10, stock: 100);
        var customers = await Task.WhenAll(Enumerable.Range(0, buyers).Select(_ => app.SignInAsNewCustomerAsync()));

        var responses = await Task.WhenAll(customers.Select((customer, i) => customer.PostAsJsonAsync("/api/orders",
            i % 2 == 0
                ? Order(20, (first.Id, 1), (second.Id, 1))
                : Order(20, (second.Id, 1), (first.Id, 1)))));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
        Assert.Equal(100 - buyers, await StockOfAsync(first.Id));
        Assert.Equal(100 - buyers, await StockOfAsync(second.Id));
    }

    [Fact]
    public async Task Customers_cannot_see_each_others_orders()
    {
        var product = await app.AddProductAsync(price: 10);
        using var owner = await app.SignInAsNewCustomerAsync();
        using var stranger = await app.SignInAsNewCustomerAsync();
        var order = await (await owner.PostAsJsonAsync("/api/orders", Order(10, (product.Id, 1)))).ReadAsync<OrderDto>();

        await (await stranger.GetAsync($"/api/orders/{order.Id}")).AssertProblemAsync(HttpStatusCode.NotFound);
        Assert.Empty((await stranger.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders"))!.Items);
        Assert.Equal(order.Id, Assert.Single((await owner.GetFromJsonAsync<PagedResult<OrderDto>>("/api/orders"))!.Items).Id);
    }

    [Fact]
    public async Task An_old_order_still_shows_what_was_bought_after_the_product_is_deleted()
    {
        var product = await app.AddProductAsync(price: 250);
        using var customer = await app.SignInAsNewCustomerAsync();
        using var admin = await app.SignInAsAdminAsync();
        var order = await (await customer.PostAsJsonAsync("/api/orders", Order(250, (product.Id, 1)))).ReadAsync<OrderDto>();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/products/{product.Id}")).StatusCode);

        var later = await customer.GetFromJsonAsync<OrderDto>($"/api/orders/{order.Id}");
        Assert.Equal(new OrderLineDto(null, product.Name, 250, 1), Assert.Single(later!.Lines));
    }

    [Fact]
    public async Task A_deleted_product_cannot_be_ordered()
    {
        using var customer = await app.SignInAsNewCustomerAsync();

        var response = await customer.PostAsJsonAsync("/api/orders", Order(10, (int.MaxValue, 1)));

        await response.AssertProblemAsync(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100)]
    public async Task The_quantity_must_make_sense(int quantity)
    {
        var product = await app.AddProductAsync(price: 10);
        using var customer = await app.SignInAsNewCustomerAsync();

        var response = await customer.PostAsJsonAsync("/api/orders", Order(10, (product.Id, quantity)));

        await response.AssertProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task An_empty_order_is_refused()
    {
        using var customer = await app.SignInAsNewCustomerAsync();
        await (await customer.PostAsJsonAsync("/api/orders", Order(10))).AssertProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Ordering_needs_an_account()
    {
        using var visitor = app.CreateClient();
        var response = await visitor.PostAsJsonAsync("/api/orders", Order(10, (1, 1)));
        await response.AssertProblemAsync(HttpStatusCode.Unauthorized);
    }
}
