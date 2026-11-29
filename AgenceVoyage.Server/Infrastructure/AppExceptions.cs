namespace AgenceVoyage.Server.Infrastructure;

// Erreurs "métier" : chacune correspond à un code HTTP renvoyé au client.
public abstract class AppException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed class ValidationAppException(string message) : AppException(message, StatusCodes.Status400BadRequest);

public sealed class UnauthorizedAppException(string message) : AppException(message, StatusCodes.Status401Unauthorized);

public sealed class ForbiddenAppException(string message) : AppException(message, StatusCodes.Status403Forbidden);

public sealed class NotFoundAppException(string message) : AppException(message, StatusCodes.Status404NotFound);

public sealed class ConflictAppException(string message) : AppException(message, StatusCodes.Status409Conflict);
