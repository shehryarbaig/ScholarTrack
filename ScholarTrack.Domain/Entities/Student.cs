namespace ScholarTrack.Domain.Entities;

public class Student
{
    public Guid Id { get; set; }

    public Guid SchoolId { get; set; }

    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public required string RollNumber { get; set; }

    public required string GradeLevel { get; set; }

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
}
