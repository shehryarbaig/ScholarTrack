namespace ScholarTrack.Application.DTOs.Students;

public record StudentResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string RollNumber,
    string GradeLevel);
