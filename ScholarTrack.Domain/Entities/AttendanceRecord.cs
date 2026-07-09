using ScholarTrack.Domain.Enums;

namespace ScholarTrack.Domain.Entities;

public class AttendanceRecord
{
    public Guid Id { get; set; }

    public Guid SchoolId { get; set; }

    public Guid StudentId { get; set; }

    public Student? Student { get; set; }

    public DateOnly Date { get; set; }

    public AttendanceStatus Status { get; set; }

    public string? Remarks { get; set; }
}
