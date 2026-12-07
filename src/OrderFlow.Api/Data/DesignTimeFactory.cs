using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OrderFlow.Api.Data;

// Chỉ dùng cho `dotnet ef migrations`: tránh khởi chạy cả host (cần DB + secret thật).
public class DesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=OrderFlow;User Id=sa;Password=design-time-only;TrustServerCertificate=True")
            .Options);
}
