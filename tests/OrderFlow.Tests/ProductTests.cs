using System.Net;
using System.Net.Http.Json;
using OrderFlow.Api.Contracts;

namespace OrderFlow.Tests;

public class ProductTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Admin_can_create_and_read_product()
    {
        var admin = await AdminAsync();

        var created = await NewProductAsync(admin, stock: 5, price: 12.5m);
        var res = await Anon().GetAsync($"/api/products/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var read = await res.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.Equal(created.Sku, read!.Sku);
        Assert.Equal(5, read.Stock);
        Assert.Equal(12.5m, read.Price);
    }

    [Fact]
    public async Task Normal_user_cannot_create_product()
    {
        var user = await UserAsync();

        var res = await user.PostAsJsonAsync("/api/products",
            new CreateProductRequest($"SKU-{Guid.NewGuid():N}", "x", 1m, 1));

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Anonymous_cannot_create_product()
    {
        var res = await Anon().PostAsJsonAsync("/api/products",
            new CreateProductRequest($"SKU-{Guid.NewGuid():N}", "x", 1m, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Duplicate_sku_conflicts()
    {
        var admin = await AdminAsync();
        var first = await NewProductAsync(admin, stock: 1);

        var res = await admin.PostAsJsonAsync("/api/products",
            new CreateProductRequest(first.Sku, "again", 1m, 1));

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
    }

    [Fact]
    public async Task Unknown_product_is_not_found()
    {
        var res = await Anon().GetAsync($"/api/products/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task List_is_paged()
    {
        var admin = await AdminAsync();
        for (var i = 0; i < 3; i++) await NewProductAsync(admin, stock: 1);

        var res = await Anon().GetAsync("/api/products?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var page = await res.Content.ReadFromJsonAsync<PagedResponse<ProductResponse>>();
        Assert.Equal(2, page!.Items.Count);
        Assert.Equal(1, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.True(page.TotalCount >= 3);
    }
}
