namespace HireMe.DomainModel.DTOs.Common;

/// <summary>
/// Standardized error response for validation and other errors.
/// </summary>
public class ErrorResponse
{
    public string Message { get; set; } = null!;
    public Dictionary<string, string[]>? Errors { get; set; }
    public int StatusCode { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public static ErrorResponse ValidationError(Dictionary<string, string[]> errors)
    {
        return new ErrorResponse
        {
            Message = "Валидирането е неуспешно",
            Errors = errors,
            StatusCode = 400
        };
    }

    public static ErrorResponse BadRequest(string message)
    {
        return new ErrorResponse
        {
            Message = message,
            StatusCode = 400
        };
    }

    public static ErrorResponse NotFound(string message)
    {
        return new ErrorResponse
        {
            Message = message,
            StatusCode = 404
        };
    }

    public static ErrorResponse Unauthorized(string message = "Неоторизиран достъп")
    {
        return new ErrorResponse
        {
            Message = message,
            StatusCode = 401
        };
    }

    public static ErrorResponse Forbidden(string message = "Достъпът е забранен")
    {
        return new ErrorResponse
        {
            Message = message,
            StatusCode = 403
        };
    }

    public static ErrorResponse InternalServerError(string message = "Възникна грешка при обработката на заявката")
    {
        return new ErrorResponse
        {
            Message = message,
            StatusCode = 500
        };
    }
}
