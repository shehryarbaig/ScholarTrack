using Microsoft.EntityFrameworkCore;
using ScholarTrack.Application.Interfaces.Services;
using ScholarTrack.Domain.Entities;

namespace ScholarTrack.Infrastructure.Data;

public class ScholarTrackDbContext : DbContext
{
    private readonly ITenantService _tenantService;

    public ScholarTrackDbContext(DbContextOptions<ScholarTrackDbContext> options, ITenantService tenantService)
        : base(options)
    {
        _tenantService = tenantService;
    }

    public DbSet<Student> Students => Set<Student>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(s => s.Id);

            entity.Property(s => s.SchoolId)
                .IsRequired()
                .HasDefaultValue(Guid.Empty);

            entity.Property(s => s.FirstName)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(s => s.LastName)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(s => s.RollNumber)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(s => s.GradeLevel)
                .IsRequired()
                .HasMaxLength(50);

            // Roll numbers are unique per school, not globally — two different
            // schools may each have their own "STU-2026-0001".
            entity.HasIndex(s => new { s.SchoolId, s.RollNumber })
                .IsUnique();

            entity.HasQueryFilter(s => s.SchoolId == _tenantService.SchoolId);
        });

        modelBuilder.Entity<AttendanceRecord>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.SchoolId)
                .IsRequired()
                .HasDefaultValue(Guid.Empty);

            entity.Property(a => a.Remarks)
                .HasMaxLength(500);

            entity.HasOne(a => a.Student)
                .WithMany(s => s.AttendanceRecords)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(a => new { a.StudentId, a.Date })
                .IsUnique();

            entity.HasQueryFilter(a => a.SchoolId == _tenantService.SchoolId);
        });
    }
}
