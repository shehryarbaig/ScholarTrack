namespace ScholarTrack.Application.Interfaces.Services;

public interface IGuardianNotificationService
{
    Task<bool> NotifyAbsenceAsync(Guid studentId, string studentName, DateOnly date, CancellationToken cancellationToken);
}
