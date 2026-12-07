using System.Net;
using System.Net.Http.Json;
using OrderFlow.Api.Contracts;

namespace OrderFlow.Tests;

public class OrderTests(ApiFactory factory) : ApiTestBase(factory), IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Create_order_decrements_stock_and_snapshots_price()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 10, price: 4.5m);
        var user = await UserAsync();

        var res = await user.PostAsJsonAsync("/api/orders", Order((product.Id, 3)));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var order = await res.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("Confirmed", order!.Status);
        Assert.Equal(13.5m, order.Total);
        Assert.Equal(4.5m, Assert.Single(order.Items).UnitPrice);
        Assert.Equal(7, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Insufficient_stock_conflicts_and_leaves_stock_unchanged()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 2);
        var user = await UserAsync();

        var res = await user.PostAsJsonAsync("/api/orders", Order((product.Id, 3)));

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal(2, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Failed_line_rolls_back_stock_taken_by_earlier_lines()
    {
        var admin = await AdminAsync();
        var plenty = await NewProductAsync(admin, stock: 10);
        var scarce = await NewProductAsync(admin, stock: 1);
        var user = await UserAsync();

        var res = await user.PostAsJsonAsync("/api/orders", Order((plenty.Id, 4), (scarce.Id, 2)));

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal(10, await StockAsync(plenty.Id));
        Assert.Equal(1, await StockAsync(scarce.Id));
    }

    [Fact]
    public async Task Duplicate_lines_for_same_product_are_merged()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 10);
        var user = await UserAsync();

        var res = await user.PostAsJsonAsync("/api/orders", Order((product.Id, 2), (product.Id, 3)));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var order = await res.Content.ReadFromJsonAsync<OrderResponse>();
        var line = Assert.Single(order!.Items);
        Assert.Equal(5, line.Quantity);
        Assert.Equal(5, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Cancel_restores_stock()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 10);
        var user = await UserAsync();
        var order = await (await user.PostAsJsonAsync("/api/orders", Order((product.Id, 4))))
            .Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(6, await StockAsync(product.Id));

        var res = await user.PostAsync($"/api/orders/{order!.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Cancelled", (await res.Content.ReadFromJsonAsync<OrderResponse>())!.Status);
        Assert.Equal(10, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Cancel_twice_conflicts_and_does_not_restore_stock_twice()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 10);
        var user = await UserAsync();
        var order = await (await user.PostAsJsonAsync("/api/orders", Order((product.Id, 4))))
            .Content.ReadFromJsonAsync<OrderResponse>();
        (await user.PostAsync($"/api/orders/{order!.Id}/cancel", null)).EnsureSuccessStatusCode();

        var res = await user.PostAsync($"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal(10, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Other_user_cannot_read_order_but_owner_and_admin_can()
    {
        var admin = await AdminAsync();
        var product = await NewProductAsync(admin, stock: 5);
        var owner = await UserAsync();
        var stranger = await UserAsync();
        var order = await (await owner.PostAsJsonAsync("/api/orders", Order((product.Id, 1))))
            .Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/orders/{order!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync($"/api/orders/{order.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/api/orders/{order.Id}")).StatusCode);
    }

    [Fact]
    public async Task Other_user_cannot_cancel_order()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 5);
        var owner = await UserAsync();
        var stranger = await UserAsync();
        var order = await (await owner.PostAsJsonAsync("/api/orders", Order((product.Id, 2))))
            .Content.ReadFromJsonAsync<OrderResponse>();

        var res = await stranger.PostAsync($"/api/orders/{order!.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal(3, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Invalid_body_is_bad_request()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 5);
        var user = await UserAsync();

        var zeroQty = await user.PostAsJsonAsync("/api/orders", Order((product.Id, 0)));
        var noItems = await user.PostAsJsonAsync("/api/orders", new { items = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.BadRequest, zeroQty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noItems.StatusCode);
        Assert.Equal(5, await StockAsync(product.Id));
    }

    [Fact]
    public async Task Unknown_product_is_not_found()
    {
        var user = await UserAsync();

        var res = await user.PostAsJsonAsync("/api/orders", Order((Guid.NewGuid(), 1)));

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task Order_requires_authentication()
    {
        var res = await Anon().PostAsJsonAsync("/api/orders", Order((Guid.NewGuid(), 1)));

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task List_returns_only_my_orders()
    {
        var product = await NewProductAsync(await AdminAsync(), stock: 10);
        var me = await UserAsync();
        var other = await UserAsync();
        (await me.PostAsJsonAsync("/api/orders", Order((product.Id, 1)))).EnsureSuccessStatusCode();
        (await other.PostAsJsonAsync("/api/orders", Order((product.Id, 1)))).EnsureSuccessStatusCode();

        var mine = await me.GetFromJsonAsync<List<OrderResponse>>("/api/orders");

        Assert.Single(mine!);
    }
}
