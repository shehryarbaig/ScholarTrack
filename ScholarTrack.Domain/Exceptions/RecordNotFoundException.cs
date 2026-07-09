namespace ScholarTrack.Domain.Exceptions;

public sealed class RecordNotFoundException : DomainException
{
    public RecordNotFoundException(string entityName, object key)
        : base($"{entityName} with key '{key}' was not found.")
    {
    }
}
