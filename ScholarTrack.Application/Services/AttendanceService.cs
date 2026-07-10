using System.Collections.Concurrent;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;
using ScholarTrack.Domain.Exceptions;

namespace ScholarTrack.Application.Services;

public class AttendanceService : IAttendanceService
{
    private const int MaxConcurrentNotifications = 5;

    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly ITenantService _tenantService;
    private readonly IGuardianNotificationService _guardianNotificationService;

    public AttendanceService(
        IAttendanceRepository attendanceRepository,
        IStudentRepository studentRepository,
        ITenantService tenantService,
        IGuardianNotificationService guardianNotificationService)
    {
        _attendanceRepository = attendanceRepository;
        _studentRepository = studentRepository;
        _tenantService = tenantService;
        _guardianNotificationService = guardianNotificationService;
    }

    public async Task<AttendanceRecordResponse> MarkAttendanceAsync(MarkAttendanceRequest request, CancellationToken cancellationToken)
    {
        await GetStudentOrThrowAsync(request.StudentId, cancellationToken);

        var existingRecord = await _attendanceRepository.GetByStudentAndDateAsync(request.StudentId, request.Date, cancellationToken);
        if (existingRecord is not null)
        {
            throw new DuplicateAttendanceException(request.StudentId, request.Date);
        }

        var record = new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            SchoolId = _tenantService.SchoolId,
            StudentId = request.StudentId,
            Date = request.Date,
            Status = request.Status,
            Remarks = request.Remarks
        };

        await _attendanceRepository.AddAsync(record, cancellationToken);

        return ToResponse(record);
    }

    public async Task<AttendanceRecordResponse> UpdateAttendanceAsync(Guid id, UpdateAttendanceRequest request, CancellationToken cancellationToken)
    {
        var record = await _attendanceRepository.GetByIdAsync(id, cancellationToken);
        if (record is null)
        {
            throw new RecordNotFoundException(nameof(AttendanceRecord), id);
        }

        record.Status = request.Status;
        record.Remarks = request.Remarks;

        await _attendanceRepository.UpdateAsync(record, cancellationToken);

        return ToResponse(record);
    }

    public async Task<IReadOnlyList<AttendanceRecordResponse>> GetStudentAttendanceHistoryAsync(
        Guid studentId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        await GetStudentOrThrowAsync(studentId, cancellationToken);

        var records = await _attendanceRepository.GetByStudentAndDateRangeAsync(studentId, startDate, endDate, cancellationToken);
        return records.Select(ToResponse).ToList();
    }

    public async Task<DailyAttendanceSummaryResponse> GetDailySummaryAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var records = await _attendanceRepository.GetByDateAsync(date, cancellationToken);

        var totalPresent = records.Count(r => r.Status == AttendanceStatus.Present);
        var totalAbsent = records.Count(r => r.Status == AttendanceStatus.Absent);
        var totalLate = records.Count(r => r.Status == AttendanceStatus.Late);
        var totalExcused = records.Count(r => r.Status == AttendanceStatus.Excused);

        return new DailyAttendanceSummaryResponse(date, totalPresent, totalAbsent, totalLate, totalExcused);
    }

    public async Task<NotifyAbsenteesResponse> NotifyAbsenteesAsync(DateOnly date, CancellationToken cancellationToken)
    {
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

    private async Task<Student> GetStudentOrThrowAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken);
        if (student is null)
        {
            throw new RecordNotFoundException(nameof(Student), studentId);
        }

        return student;
    }

    private static AttendanceRecordResponse ToResponse(AttendanceRecord record) =>
        new(record.Id, record.StudentId, record.Date, record.Status, record.Remarks);
}
