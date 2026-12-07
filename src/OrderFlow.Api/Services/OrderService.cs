using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Contracts;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Middleware;

namespace OrderFlow.Api.Services;

public class OrderService(AppDbContext db, ILogger<OrderService> log)
{
    public async Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest req, CancellationToken ct)
    {
        // Gộp dòng trùng sản phẩm, sắp theo id để mọi request khoá dòng cùng thứ tự (tránh deadlock).
        var lines = req.Items.GroupBy(i => i.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: g.Sum(x => x.Quantity)))
            .OrderBy(l => l.ProductId).ToList();
        var ids = lines.Select(l => l.ProductId).ToList();

        var products = await db.Products.AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var missing = ids.Where(id => !products.ContainsKey(id)).ToList();
        if (missing.Count > 0)
            throw new NotFoundException($"Unknown product id(s): {string.Join(", ", missing)}.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var (productId, qty) in lines)
        {
            // UPDATE có điều kiện là 1 câu lệnh nguyên tử: 2 đơn tranh nhau hàng cuối thì chỉ 1 đơn thắng,
            // không có read-then-write nên không bán lố tồn kho.
            var updated = await db.Products
                .Where(p => p.Id == productId && p.Stock >= qty)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock - qty), ct);
            if (updated == 0)
            {
                log.LogWarning("order.create.insufficient_stock userId={UserId} productId={ProductId} sku={Sku} requested={Requested}",
                    userId, productId, products[productId].Sku, qty);
                throw new ConflictException($"Insufficient stock for SKU '{products[productId].Sku}'.");
            }
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Status = OrderStatus.Confirmed,
            CreatedAtUtc = DateTime.UtcNow,
            Items = lines.Select(l => new OrderItem
            {
                Id = Guid.NewGuid(),
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = products[l.ProductId].Price,
            }).ToList(),
        };
        order.Total = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        log.LogInformation("order.created orderId={OrderId} userId={UserId} lines={Lines} total={Total}",
            order.Id, userId, order.Items.Count, order.Total);
        return ToResponse(order);
    }

    public async Task<IReadOnlyList<OrderResponse>> ListMineAsync(Guid userId, CancellationToken ct)
    {
        var orders = await db.Orders.AsNoTracking().Include(o => o.Items)
            .Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAtUtc).Take(100).ToListAsync(ct);
        return orders.Select(ToResponse).ToList();
    }

    public async Task<OrderResponse> GetAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct) =>
        ToResponse(await LoadVisibleAsync(orderId, userId, isAdmin, ct));

    public async Task<OrderResponse> CancelAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct)
    {
        var order = await LoadVisibleAsync(orderId, userId, isAdmin, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Chuyển trạng thái có điều kiện: 2 lần huỷ đồng thời chỉ 1 lần hoàn kho.
        var changed = await db.Orders
            .Where(o => o.Id == orderId && o.Status == OrderStatus.Confirmed)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, OrderStatus.Cancelled), ct);
        if (changed == 0)
            throw new ConflictException("Order is already cancelled.");

        foreach (var item in order.Items.OrderBy(i => i.ProductId))
        {
            var qty = item.Quantity;
            await db.Products.Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + qty), ct);
        }
        await tx.CommitAsync(ct);

        log.LogInformation("order.cancelled orderId={OrderId} userId={UserId}", orderId, userId);
        order.Status = OrderStatus.Cancelled;
        return ToResponse(order);
    }

    // Đơn của người khác trả 404 chứ không 403, để không lộ id nào tồn tại.
    private async Task<Order> LoadVisibleAsync(Guid orderId, Guid userId, bool isAdmin, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null || (!isAdmin && order.UserId != userId))
            throw new NotFoundException($"Order {orderId} not found.");
        return order;
    }

    private static OrderResponse ToResponse(Order o) => new(
        o.Id, o.Status.ToString(), o.Total, o.CreatedAtUtc,
        o.Items.Select(i => new OrderLineResponse(i.ProductId, i.Quantity, i.UnitPrice)).ToList());
}
