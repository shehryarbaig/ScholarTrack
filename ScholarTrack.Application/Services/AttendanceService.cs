using System.Collections.Concurrent;
using CSharpFunctionalExtensions;
using ScholarTrack.Application.DTOs.Attendance;
using ScholarTrack.Application.Interfaces.Repositories;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;
using ScholarTrack.Domain.Enums;
using ScholarTrack.Domain.Errors;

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

    public async Task<Result<AttendanceRecordResponse, DomainError>> MarkAttendanceAsync(MarkAttendanceRequest request, CancellationToken cancellationToken)
    {
        return await Result.Success<MarkAttendanceRequest, DomainError>(request)
            .Ensure(async req => await _studentRepository.GetByIdAsync(req.StudentId, cancellationToken) is not null,
                DomainErrors.Attendance.StudentNotFound(request.StudentId))
            .Ensure(async req => await _attendanceRepository.GetByStudentAndDateAsync(req.StudentId, req.Date, cancellationToken) is null,
                DomainErrors.Attendance.DuplicateRecord(request.StudentId, request.Date))
            .Map(req => CreateAttendanceRecordEntity(req))
            .Tap(async record => await _attendanceRepository.AddAsync(record, cancellationToken))
            .Map(record => ToResponse(record));
    }

    public async Task<Result<AttendanceRecordResponse, DomainError>> UpdateAttendanceAsync(Guid id, UpdateAttendanceRequest request, CancellationToken cancellationToken)
    {
        return await Result.Success<Guid, DomainError>(id)
            .Bind(async recordId => await _attendanceRepository.GetByIdAsync(recordId, cancellationToken) is { } record
                ? Result.Success<AttendanceRecord, DomainError>(record)
                : Result.Failure<AttendanceRecord, DomainError>(DomainErrors.Attendance.RecordNotFound(recordId)))
            .Tap(r =>
            {
                r.Status = request.Status;
                r.Remarks = request.Remarks;
            })
            .Tap(async r => await _attendanceRepository.UpdateAsync(r, cancellationToken))
            .Map(r => ToResponse(r));
    }

    public async Task<Result<IReadOnlyList<AttendanceRecordResponse>, DomainError>> GetStudentAttendanceHistoryAsync(
        Guid studentId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        return await Result.Success<Guid, DomainError>(studentId)
            .Ensure(async id => await _studentRepository.GetByIdAsync(id, cancellationToken) is not null,
                DomainErrors.Attendance.StudentNotFound(studentId))
            .Map(async id => (IReadOnlyList<AttendanceRecordResponse>)(await _attendanceRepository
                .GetByStudentAndDateRangeAsync(id, startDate, endDate, cancellationToken)).Select(ToResponse).ToList());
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

    private AttendanceRecord CreateAttendanceRecordEntity(MarkAttendanceRequest request) => new()
    {
        Id = Guid.NewGuid(),
        SchoolId = _tenantService.SchoolId,
        StudentId = request.StudentId,
        Date = request.Date,
        Status = request.Status,
        Remarks = request.Remarks
    };

    private static AttendanceRecordResponse ToResponse(AttendanceRecord record) =>
        new(record.Id, record.StudentId, record.Date, record.Status, record.Remarks);
}
