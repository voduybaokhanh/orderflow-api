using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Contracts;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Middleware;

namespace OrderFlow.Api.Services;

public class ProductService(AppDbContext db)
{
    public const int MaxPageSize = 100;

    public async Task<ProductResponse> CreateAsync(CreateProductRequest req, CancellationToken ct)
    {
        var sku = req.Sku.Trim().ToUpperInvariant();
        var p = new Product { Id = Guid.NewGuid(), Sku = sku, Name = req.Name.Trim(), Price = req.Price, Stock = req.Stock };
        db.Products.Add(p);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            if (await db.Products.AsNoTracking().AnyAsync(x => x.Sku == sku, ct))
                throw new ConflictException($"SKU '{sku}' already exists.");
            throw new InvalidOperationException("Failed to save product.", ex);
        }
        return ToResponse(p);
    }

    public async Task<PagedResponse<ProductResponse>> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var query = db.Products.AsNoTracking();
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(p => p.Sku).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductResponse(p.Id, p.Sku, p.Name, p.Price, p.Stock))
            .ToListAsync(ct);
        return new PagedResponse<ProductResponse>(items, page, pageSize, total);
    }

    public async Task<ProductResponse> GetAsync(Guid id, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException($"Product {id} not found.");
        return ToResponse(p);
    }

    private static ProductResponse ToResponse(Product p) => new(p.Id, p.Sku, p.Name, p.Price, p.Stock);
}
