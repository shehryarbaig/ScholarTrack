namespace ScholarTrack.Domain.Errors;

public static class DomainErrors
{
    public static class Student
    {
        public static DomainError DuplicateRollNumber(string rollNumber) => DomainError.Conflict(
            "Student.DuplicateRollNumber",
            "Duplicate roll number",
            $"A student with roll number '{rollNumber}' already exists.");
    }

    public static class Attendance
    {
        public static DomainError StudentNotFound(Guid studentId) => DomainError.NotFound(
            "Attendance.StudentNotFound",
            "Record not found",
            $"Student with key '{studentId}' was not found.");

        public static DomainError RecordNotFound(Guid id) => DomainError.NotFound(
            "Attendance.RecordNotFound",
            "Record not found",
            $"AttendanceRecord with key '{id}' was not found.");

        public static DomainError DuplicateRecord(Guid studentId, DateOnly date) => DomainError.Conflict(
            "Attendance.DuplicateRecord",
            "Duplicate attendance record",
            $"An attendance record for student '{studentId}' on '{date:yyyy-MM-dd}' already exists.");
    }

    public static class Auth
    {
        public static DomainError InvalidCredentials() => DomainError.Unauthorized(
            "Auth.InvalidCredentials",
            "Invalid credentials",
            "Invalid username or password.");
    }
}
