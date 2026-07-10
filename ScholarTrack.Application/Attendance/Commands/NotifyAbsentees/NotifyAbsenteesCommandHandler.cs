using System.Collections.Concurrent;
using MediatR;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Application.Attendance.Commands.NotifyAbsentees;

public class NotifyAbsenteesCommandHandler : IRequestHandler<NotifyAbsenteesCommand, NotifyAbsenteesResponse>
{
    private const int MaxConcurrentNotifications = 5;

    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IGuardianNotificationService _guardianNotificationService;

    public NotifyAbsenteesCommandHandler(
        IAttendanceRepository attendanceRepository, IStudentRepository studentRepository, IGuardianNotificationService guardianNotificationService)
    {
        _attendanceRepository = attendanceRepository;
        _studentRepository = studentRepository;
        _guardianNotificationService = guardianNotificationService;
    }

    public async Task<NotifyAbsenteesResponse> Handle(NotifyAbsenteesCommand command, CancellationToken cancellationToken)
    {
        var date = command.Date;

        // Everything that touches the DbContext happens here, sequentially, before any
        // concurrent work starts — the DbContext is Scoped and not thread-safe, so it must
        // never be queried from more than one place at the same time.
        var records = await _attendanceRepository.GetByDateAsync(date, cancellationToken);
        var absentRecords = records.Where(r => r.Status == AttendanceStatus.Absent).ToList();

        if (absentRecords.Count == 0)
        {
            return new NotifyAbsenteesResponse(date, TotalAbsent: 0, NotifiedSuccessfully: 0, Failed: 0, Results: []);
        }

        var studentIds = absentRecords.Select(r => r.StudentId).Distinct().ToList();
        var students = await _studentRepository.GetByIdsAsync(studentIds, cancellationToken);
        var studentsById = students.ToDictionary(s => s.Id);

        // From here on, nothing touches the database — each notification call is an independent,
        // external, HTTP-bound operation, so it's safe (and much faster than sequential awaits)
        // to run them concurrently. MaxDegreeOfParallelism caps how many run at once, so we don't
        // hammer the third-party service with an unbounded burst of simultaneous requests.
        var results = new ConcurrentBag<GuardianNotificationResult>();

        await Parallel.ForEachAsync(
            absentRecords,
            new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentNotifications, CancellationToken = cancellationToken },
            async (record, ct) =>
            {
                var student = studentsById[record.StudentId];
                var studentName = $"{student.FirstName} {student.LastName}";

                bool success;
                string? errorMessage = null;
                try
                {
                    success = await _guardianNotificationService.NotifyAbsenceAsync(
                        new GuardianNotificationRequest(record.StudentId, studentName, date), ct);
                    if (!success)
                    {
                        errorMessage = "Notification provider reported failure.";
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    success = false;
                    errorMessage = ex.Message;
                }

                results.Add(new GuardianNotificationResult(record.StudentId, studentName, success, errorMessage));
            });

        var resultList = results.ToList();
        var successCount = resultList.Count(r => r.Success);

        return new NotifyAbsenteesResponse(
            date,
            TotalAbsent: absentRecords.Count,
            NotifiedSuccessfully: successCount,
            Failed: resultList.Count - successCount,
            Results: resultList);
    }
}
