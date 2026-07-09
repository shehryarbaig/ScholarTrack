namespace ScholarTrack.Domain.Exceptions;

public sealed class DuplicateAttendanceException : DomainException
{
    public DuplicateAttendanceException(Guid studentId, DateOnly date)
        : base($"An attendance record for student '{studentId}' on '{date:yyyy-MM-dd}' already exists.")
    {
    }
}
