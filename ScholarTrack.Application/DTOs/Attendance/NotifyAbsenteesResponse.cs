namespace ScholarTrack.Application.DTOs.Attendance;

public record NotifyAbsenteesResponse(
    DateOnly Date,
    int TotalAbsent,
    int NotifiedSuccessfully,
    int Failed,
    IReadOnlyList<GuardianNotificationResult> Results);
