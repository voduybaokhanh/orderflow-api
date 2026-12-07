namespace OrderFlow.Api.Domain;

public enum OrderStatus { Confirmed = 1, Cancelled = 2 }

public static class Roles
{
    public const string User = "User";
    public const string Admin = "Admin";
}

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.User;
}

public class Product
{
    public Guid Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class Order
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public OrderStatus Status { get; set; }
    public decimal Total { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}

public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    // Giá chụp tại thời điểm đặt: đổi giá sản phẩm sau đó không làm đổi đơn cũ.
    public decimal UnitPrice { get; set; }
}
