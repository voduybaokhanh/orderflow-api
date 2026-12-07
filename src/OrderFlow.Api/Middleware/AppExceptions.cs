namespace OrderFlow.Api.Middleware;

public abstract class AppException(string code, string message, int statusCode) : Exception(message)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
}

public class NotFoundException(string message) : AppException("not_found", message, StatusCodes.Status404NotFound);
public class ConflictException(string message) : AppException("conflict", message, StatusCodes.Status409Conflict);
public class UnauthorizedAppException(string message) : AppException("unauthorized", message, StatusCodes.Status401Unauthorized);
