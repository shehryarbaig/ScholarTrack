namespace ScholarTrack.Domain.Errors;

public enum DomainErrorType
{
    NotFound,
    Conflict,
    Unauthorized
}

public sealed record DomainError(string Code, string Title, string Message, DomainErrorType Type)
{
    public static DomainError NotFound(string code, string title, string message) =>
        new(code, title, message, DomainErrorType.NotFound);

    public static DomainError Conflict(string code, string title, string message) =>
        new(code, title, message, DomainErrorType.Conflict);

    public static DomainError Unauthorized(string code, string title, string message) =>
        new(code, title, message, DomainErrorType.Unauthorized);
}
