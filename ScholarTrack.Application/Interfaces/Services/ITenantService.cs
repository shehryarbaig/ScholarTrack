namespace ScholarTrack.Application.Interfaces.Services;

public interface ITenantService
{
    Guid SchoolId { get; }

    void SetSchoolId(Guid schoolId);
}
