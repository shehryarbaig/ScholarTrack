namespace ScholarTrack.Domain.Exceptions;

public sealed class InvalidTenantHeaderException : DomainException
{
    private InvalidTenantHeaderException(string message) : base(message)
    {
    }

    public static InvalidTenantHeaderException Missing() =>
        new("The 'X-School-Id' header is required.");

    public static InvalidTenantHeaderException Malformed(string value) =>
        new($"The 'X-School-Id' header value '{value}' is not a valid GUID.");
}
