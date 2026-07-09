using ScholarTrack.Application.Interfaces;

namespace ScholarTrack.Infrastructure.Tenancy;

public class TenantService : ITenantService
{
    public Guid SchoolId { get; private set; }

    public void SetSchoolId(Guid schoolId)
    {
        SchoolId = schoolId;
    }
}
