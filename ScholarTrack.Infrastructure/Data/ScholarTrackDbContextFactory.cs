using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ScholarTrack.Infrastructure.Tenancy;

namespace ScholarTrack.Infrastructure.Data;

public class ScholarTrackDbContextFactory : IDesignTimeDbContextFactory<ScholarTrackDbContext>
{
    public ScholarTrackDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ScholarTrackDbContext>();
        optionsBuilder.UseSqlServer("Server=localhost;Database=ScholarTrackDb;Trusted_Connection=True;TrustServerCertificate=True;");

        return new ScholarTrackDbContext(optionsBuilder.Options, new TenantService());
    }
}
