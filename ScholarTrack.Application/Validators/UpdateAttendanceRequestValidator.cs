using FluentValidation;
using ScholarTrack.Application.DTOs.Attendance;

namespace ScholarTrack.Application.Validators;

public class UpdateAttendanceRequestValidator : AbstractValidator<UpdateAttendanceRequest>
{
    public UpdateAttendanceRequestValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Remarks)
            .MaximumLength(500);
    }
}
