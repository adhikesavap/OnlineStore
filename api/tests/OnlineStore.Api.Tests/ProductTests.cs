using System.Net;
using System.Net.Http.Json;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Tests;

public class ProductTests(StoreApp app)
{
    private static SaveProductRequest Edit(ProductDto product) => new(
        product.Name, product.Description, product.Price, product.Stock, product.ImageUrl, product.CategoryId, product.Version);

    [Fact]
    public async Task Anyone_can_look_but_only_admins_can_change_products()
    {
        var product = await app.AddProductAsync();
        using var visitor = app.CreateClient();
        using var customer = await app.SignInAsNewCustomerAsync();

        Assert.Equal(product.Name, (await visitor.GetFromJsonAsync<ProductDto>($"/api/products/{product.Id}"))!.Name);

        foreach (var (client, expected) in new[] { (visitor, HttpStatusCode.Unauthorized), (customer, HttpStatusCode.Forbidden) })
        {
            var path = $"/api/products/{product.Id}";
            Assert.Equal(expected, (await client.PostAsJsonAsync("/api/products", Edit(product))).StatusCode);
            Assert.Equal(expected, (await client.PutAsJsonAsync(path, Edit(product))).StatusCode);
            Assert.Equal(expected, (await client.DeleteAsync(path)).StatusCode);
        }
    }

    [Fact]
    public async Task Search_looks_at_the_name_and_the_category()
    {
        var word = app.Unique("zebra").Replace(" ", "");
        var product = await app.AddProductAsync(name: $"Striped {word} mug", categoryId: 4);
        using var client = app.CreateClient();

        var byName = await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/products?search={word.ToUpperInvariant()}");
        var byCategory = await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?search=grocer&pageSize=100");
        var nothing = await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?search=%25"); // a lone % is not a wildcard

        Assert.Equal(product.Id, Assert.Single(byName!.Items).Id);
        Assert.Contains(byCategory!.Items, p => p.Id == product.Id);
        Assert.All(byCategory.Items, p => Assert.Equal("Groceries", p.CategoryName));
        Assert.Empty(nothing!.Items);
    }

    [Fact]
    public async Task Paging_shows_every_product_exactly_once()
    {
        var word = app.Unique("paging").Replace(" ", "");
        for (var i = 0; i < 5; i++)
            await app.AddProductAsync(price: 10, name: $"{word} {i}"); // one price: with nothing to break the tie, SQL Server may return them in any order
        using var client = app.CreateClient();

        var pages = new List<PagedResult<ProductDto>>();
        for (var page = 1; page <= 3; page++)
            pages.Add((await client.GetFromJsonAsync<PagedResult<ProductDto>>(
                $"/api/products?search={word}&sort=PriceLowToHigh&page={page}&pageSize=2"))!);

        Assert.Equal([2, 2, 1], pages.Select(p => p.Items.Count));
        Assert.All(pages, p => Assert.Equal(5, p.Total));
        Assert.Equal(5, pages.SelectMany(p => p.Items).Select(p => p.Id).Distinct().Count());
    }

    [Theory]
    [InlineData("Name", "10,30,20")]
    [InlineData("PriceLowToHigh", "10,20,30")]
    [InlineData("PriceHighToLow", "30,20,10")]
    [InlineData("Newest", "20,10,30")]
    public async Task Products_can_be_sorted(string sort, string expectedPrices)
    {
        var word = app.Unique("sorting").Replace(" ", "");
        await app.AddProductAsync(price: 30, name: $"{word} B");
        await app.AddProductAsync(price: 10, name: $"{word} A");
        await app.AddProductAsync(price: 20, name: $"{word} C");
        using var client = app.CreateClient();

        var result = await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/products?search={word}&sort={sort}");

        Assert.Equal(expectedPrices.Split(',').Select(decimal.Parse), result!.Items.Select(p => p.Price));
    }

    [Fact]
    public async Task The_cart_can_ask_for_just_its_own_products()
    {
        var first = await app.AddProductAsync();
        var second = await app.AddProductAsync();
        await app.AddProductAsync();
        using var client = app.CreateClient();

        var result = await client.GetFromJsonAsync<PagedResult<ProductDto>>($"/api/products?ids={first.Id}&ids={second.Id}");

        Assert.Equal([first.Id, second.Id], result!.Items.Select(p => p.Id).Order());
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("sort=Cheapest")]
    public async Task Odd_searches_are_refused(string query)
    {
        using var client = app.CreateClient();
        await (await client.GetAsync($"/api/products?{query}")).AssertProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Two_admins_cannot_overwrite_each_other()
    {
        var opened = await app.AddProductAsync(price: 100);
        using var admin = await app.SignInAsAdminAsync();
        var path = $"/api/products/{opened.Id}";

        var first = await admin.PutAsJsonAsync(path, Edit(opened) with { Price = 120 });
        var second = await admin.PutAsJsonAsync(path, Edit(opened) with { Price = 90 }); // still has the old version

        var saved = await first.ReadAsync<ProductDto>();
        await second.AssertProblemAsync(HttpStatusCode.Conflict);
        Assert.Equal(120, (await admin.GetFromJsonAsync<ProductDto>(path))!.Price);

        var retry = await admin.PutAsJsonAsync(path, Edit(saved) with { Price = 90 });
        Assert.Equal(90, (await retry.ReadAsync<ProductDto>()).Price);
    }

    [Fact]
    public async Task Bad_products_are_refused()
    {
        var existing = await app.AddProductAsync();
        using var admin = await app.SignInAsAdminAsync();
        var good = new SaveProductRequest(app.Unique("Good"), null, 10, 1, "/images/a.svg", 1);

        async Task<HttpStatusCode> Try(SaveProductRequest product) =>
            (await admin.PostAsJsonAsync("/api/products", product)).StatusCode;

        Assert.Equal(HttpStatusCode.BadRequest, await Try(good with { Price = 0 }));
        Assert.Equal(HttpStatusCode.BadRequest, await Try(good with { Stock = -1 }));
        Assert.Equal(HttpStatusCode.BadRequest, await Try(good with { Name = " " }));
        Assert.Equal(HttpStatusCode.BadRequest, await Try(good with { CategoryId = 9999 }));
        Assert.Equal(HttpStatusCode.BadRequest, await Try(good with { ImageUrl = "javascript:alert(1)" }));
        Assert.Equal(HttpStatusCode.BadRequest, await Try(good with { ImageUrl = "http://example.com/shoe.png" }));
        Assert.Equal(HttpStatusCode.Conflict, await Try(good with { Name = existing.Name.ToUpperInvariant() }));
        Assert.Equal(HttpStatusCode.Created, await Try(good));
    }

    [Fact]
    public async Task A_missing_product_is_a_404()
    {
        using var client = app.CreateClient();
        await (await client.GetAsync($"/api/products/{int.MaxValue}")).AssertProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_category_can_only_be_deleted_once_it_is_empty()
    {
        using var admin = await app.SignInAsAdminAsync();
        var category = await (await admin.PostAsJsonAsync("/api/categories", new SaveCategoryRequest(app.Unique("Books"))))
            .ReadAsync<CategoryDto>();
        var product = await app.AddProductAsync(categoryId: category.Id);

        await (await admin.DeleteAsync($"/api/categories/{category.Id}")).AssertProblemAsync(HttpStatusCode.Conflict);
        await admin.DeleteAsync($"/api/products/{product.Id}");

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/categories/{category.Id}")).StatusCode);
    }

    [Fact]
    public async Task Categories_are_public_to_read_and_unique_by_name()
    {
        using var visitor = app.CreateClient();
        using var admin = await app.SignInAsAdminAsync();

        Assert.Contains((await visitor.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!, c => c.Name == "Footwear");
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await visitor.PostAsJsonAsync("/api/categories", new SaveCategoryRequest("Mine"))).StatusCode);
        await (await admin.PostAsJsonAsync("/api/categories", new SaveCategoryRequest("footwear")))
            .AssertProblemAsync(HttpStatusCode.Conflict);
    }
}
