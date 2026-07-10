using FluentValidation;
using ScholarTrack.Application.Constants;
using ScholarTrack.Application.DTOs.Students;

namespace ScholarTrack.Application.Validators;

public class CreateStudentRequestValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.RollNumber)
            .NotEmpty()
            .Matches(@"^STU-\d{4}-\d{4}$")
            .WithMessage("RollNumber must follow the pattern 'STU-{Year}-{4 digits}', e.g. 'STU-2026-0001'.");

        RuleFor(x => x.GradeLevel)
            .NotEmpty()
            .Must(grade => GradeLevels.Allowed.Contains(grade))
            .WithMessage($"GradeLevel must be one of: {string.Join(", ", GradeLevels.Allowed)}.");
    }
}
