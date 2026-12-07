using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Api.Contracts;

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password);

public record LoginRequest(
    [Required, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string Password);

public record TokenResponse(string AccessToken, DateTime ExpiresAtUtc);

public record CreateProductRequest(
    [Required, MaxLength(64)] string Sku,
    [Required, MaxLength(200)] string Name,
    [Range(0.01, 1_000_000_000)] decimal Price,
    [Range(0, 1_000_000)] int Stock);

public record ProductResponse(Guid Id, string Sku, string Name, decimal Price, int Stock);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public record OrderLineRequest(
    Guid ProductId,
    [Range(1, 1000)] int Quantity);

public record CreateOrderRequest(
    [Required, MinLength(1), MaxLength(50)] List<OrderLineRequest> Items);

public record OrderLineResponse(Guid ProductId, int Quantity, decimal UnitPrice);

public record OrderResponse(
    Guid Id, string Status, decimal Total, DateTime CreatedAtUtc, IReadOnlyList<OrderLineResponse> Items);
