namespace ScholarTrack.Application.DTOs.Students;

public record CreateStudentRequest(
    string FirstName,
    string LastName,
    string RollNumber,
    string GradeLevel);
