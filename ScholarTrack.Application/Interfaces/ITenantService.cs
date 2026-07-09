namespace ScholarTrack.Application.Interfaces;

public interface ITenantService
{
    Guid SchoolId { get; }

    void SetSchoolId(Guid schoolId);
}
