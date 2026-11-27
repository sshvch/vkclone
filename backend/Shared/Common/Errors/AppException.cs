using Microsoft.AspNetCore.Http;

namespace Shared.Errors;

/// <summary>
/// Ожидаемая ошибка приложения. Сервисы кидают такие исключения,
/// а middleware превращает их в ProblemDetails с нужным HTTP-статусом.
/// </summary>
public abstract class AppException : Exception
{
    protected AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}

public sealed class ValidationException(string message)
    : AppException(message, StatusCodes.Status400BadRequest);

public sealed class UnauthorizedException(string message)
    : AppException(message, StatusCodes.Status401Unauthorized);

public sealed class ForbiddenException(string message)
    : AppException(message, StatusCodes.Status403Forbidden);

public sealed class NotFoundException(string message)
    : AppException(message, StatusCodes.Status404NotFound);

public sealed class ConflictException(string message)
    : AppException(message, StatusCodes.Status409Conflict);
