using FluentValidation;
using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Application.Validators;

public class MarkAttendanceRequestValidator : AbstractValidator<MarkAttendanceRequest>
{
    public MarkAttendanceRequestValidator()
    {
        RuleFor(x => x.StudentId)
            .NotEmpty();

        RuleFor(x => x.Date)
            .LessThanOrEqualTo(_ => DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date cannot be in the future.");

        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Remarks)
            .MaximumLength(500);
    }
}
