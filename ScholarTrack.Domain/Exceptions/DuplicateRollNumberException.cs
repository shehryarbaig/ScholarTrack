namespace ScholarTrack.Domain.Exceptions;

public sealed class DuplicateRollNumberException : DomainException
{
    public DuplicateRollNumberException(string rollNumber)
        : base($"A student with roll number '{rollNumber}' already exists.")
    {
    }
}
