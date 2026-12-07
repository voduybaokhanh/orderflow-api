using System.ComponentModel.DataAnnotations;

namespace OrderFlow.Api.Auth;

public class JwtOptions
{
    public const string Section = "Jwt";

    // Key đọc từ env (Jwt__Key). HS256 cần >= 256 bit nên ép tối thiểu 32 ký tự, thiếu thì app không khởi động.
    [Required, MinLength(32)] public string Key { get; set; } = "";
    [Required] public string Issuer { get; set; } = "OrderFlow";
    [Range(1, 1440)] public int ExpiryMinutes { get; set; } = 60;
}
