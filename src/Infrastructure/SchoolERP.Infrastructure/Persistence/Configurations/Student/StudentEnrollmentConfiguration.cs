using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolERP.Domain.Student.Entities;

namespace SchoolERP.Infrastructure.Persistence.Configurations.Student;

public class StudentEnrollmentConfiguration : IEntityTypeConfiguration<StudentEnrollment>
{
    public void Configure(EntityTypeBuilder<StudentEnrollment> builder)
    {
        builder.ToTable("StudentEnrollments");

        builder.HasKey(x => x.Id);

        // Columns jo StudentEnrollments table mein nahi hain —
        // base.Configure() hata diya taaki MappedPropertyIgnoredWarning na aaye.
        builder.Ignore(x => x.UpdatedAt);
        builder.Ignore(x => x.IsDeleted);
        builder.Ignore(x => x.DeletedAt);

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.StudentId).IsRequired();
        builder.Property(x => x.AcademicYearId).IsRequired();
        builder.Property(x => x.ClassId).IsRequired();
        builder.Property(x => x.SectionId).IsRequired();
        builder.Property(x => x.RollNumber).HasMaxLength(50); // DB column length ke hisaab se adjust kar lena
        builder.Property(x => x.IsCurrent).IsRequired();
        builder.Property(x => x.EnrolledAt).IsRequired();
        builder.Property(x => x.LeftAt).IsRequired(false);
        builder.Property(x => x.CreatedAt).IsRequired();

        builder.HasOne(x => x.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => new { x.AcademicYearId, x.ClassId, x.SectionId });
        builder.HasIndex(x => x.StudentId)
            .HasDatabaseName("UQ_StudentEnrollments_StudentId_Current")
            .IsUnique()
            .HasFilter("[IsCurrent] = 1");
    }
}