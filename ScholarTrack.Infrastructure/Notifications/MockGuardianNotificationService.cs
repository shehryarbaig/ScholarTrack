using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Services;

namespace ScholarTrack.Infrastructure.Notifications;

// Mock third-party integration: no real guardian-notification provider (SMS/email gateway) was
// specified, so this simulates one — realistic network latency plus an occasional failure — to
// demonstrate calling an external service concurrently for multiple students. A real provider
// (e.g. an HttpClient-based Twilio/SendGrid client) would implement this same interface and could
// be swapped in via DI with no change to AttendanceService.
public class MockGuardianNotificationService : IGuardianNotificationService
{
    public async Task<bool> NotifyAbsenceAsync(GuardianNotificationRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(Random.Shared.Next(200, 800), cancellationToken);

        return Random.Shared.Next(0, 10) != 0;
    }
}
