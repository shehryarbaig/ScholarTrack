using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Application.Interfaces.Services;

public interface IGuardianNotificationService
{
    Task<bool> NotifyAbsenceAsync(GuardianNotificationRequest request, CancellationToken cancellationToken);
}
