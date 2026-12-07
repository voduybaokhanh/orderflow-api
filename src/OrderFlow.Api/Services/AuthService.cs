using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Auth;
using OrderFlow.Api.Contracts;
using OrderFlow.Api.Data;
using OrderFlow.Api.Domain;
using OrderFlow.Api.Middleware;

namespace OrderFlow.Api.Services;

public class AuthService(AppDbContext db, TokenService tokens)
{
    private readonly PasswordHasher<User> _hasher = new();

    public async Task<TokenResponse> RegisterAsync(RegisterRequest req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = new User { Id = Guid.NewGuid(), Email = email, Role = Roles.User };
        user.PasswordHash = _hasher.HashPassword(user, req.Password);
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Unique index là lớp chặn cuối cho race giữa 2 request đăng ký cùng email.
            if (await db.Users.AsNoTracking().AnyAsync(u => u.Email == email, ct))
                throw new ConflictException("Email is already registered.");
            throw new InvalidOperationException("Failed to save user.", ex);
        }
        return tokens.Issue(user);
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, ct);
        // Cùng 1 message cho "không có user" và "sai mật khẩu" để không lộ email nào đã đăng ký.
        if (user is null || _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password) == PasswordVerificationResult.Failed)
            throw new UnauthorizedAppException("Invalid email or password.");
        return tokens.Issue(user);
    }

    public async Task EnsureAdminAsync(string email, string password, CancellationToken ct)
    {
        email = email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email, ct)) return;
        var admin = new User { Id = Guid.NewGuid(), Email = email, Role = Roles.Admin };
        admin.PasswordHash = _hasher.HashPassword(admin, password);
        db.Users.Add(admin);
        await db.SaveChangesAsync(ct);
    }
}
