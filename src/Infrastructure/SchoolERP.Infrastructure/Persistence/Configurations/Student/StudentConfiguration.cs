using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentEntity = SchoolERP.Domain.Student.Entities.Student;
using SchoolERP.Infrastructure.Persistence.Configurations.Common;

namespace SchoolERP.Infrastructure.Persistence.Configurations.Student;

public class StudentConfiguration : BaseBranchOnlyEntityConfiguration<StudentEntity>
{
    public override void Configure(EntityTypeBuilder<StudentEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable("Students");

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.UserId).IsRequired(false);
        builder.Property(x => x.ParentUserId).IsRequired(false);
        builder.Property(x => x.FamilyId).IsRequired(false);

        builder.Property(x => x.EnrollmentId).HasMaxLength(50).IsRequired(false);
        builder.HasIndex(x => x.EnrollmentId)
            .HasDatabaseName("UQ_Students_EnrollmentId")
            .IsUnique()
            .HasFilter("[EnrollmentId] IS NOT NULL AND [IsDeleted] = 0");

        builder.Property(x => x.FirstName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(255);

        // Master Dropdown FKs
        builder.Property(x => x.GenderId).IsRequired(false);
        builder.Property(x => x.BloodGroupId).IsRequired(false);
        builder.Property(x => x.NationalityId).IsRequired(false);
        builder.Property(x => x.ReligionId).IsRequired(false);
        builder.Property(x => x.MotherTongueId).IsRequired(false);

        // Profile & Medical
        builder.Property(x => x.Birthplace).HasMaxLength(100);
        builder.Property(x => x.AadharNumber).HasMaxLength(20);
        builder.Property(x => x.MedicalConditions).HasColumnType("nvarchar(max)");

        // Contact & Address
        builder.Property(x => x.PersonalEmail).HasMaxLength(255);
        builder.Property(x => x.PersonalMobile).HasMaxLength(20);
        builder.Property(x => x.AlternateMobile).HasMaxLength(20);
        builder.Property(x => x.PresentAddress).HasColumnType("nvarchar(max)");
        builder.Property(x => x.PermanentAddress).HasColumnType("nvarchar(max)");
        builder.Property(x => x.IsPermanentSame).IsRequired().HasDefaultValue(false);

        // Previous Education
        builder.Property(x => x.PreviousSchool).HasMaxLength(255);
        builder.Property(x => x.PreviousBoard).HasMaxLength(100);
        builder.Property(x => x.PreviousPercentage).HasColumnType("decimal(5,2)");
        builder.Property(x => x.TransferCertificateUrl).HasMaxLength(500);

        // Academic & Status
        builder.Property(x => x.AdmissionDate).IsRequired(false);
        builder.Property(x => x.RollNumber).HasMaxLength(20);
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue("enrolled");
        builder.Property(x => x.PhotoUrl).HasMaxLength(500);
        builder.Property(x => x.CustomFields).HasColumnType("nvarchar(max)");

        // Family relationship
        builder.HasOne(x => x.Family)
            .WithMany(f => f.Students)
            .HasForeignKey(x => x.FamilyId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => x.FamilyId).HasFilter("[FamilyId] IS NOT NULL");
        builder.HasIndex(x => x.ParentUserId).HasFilter("[ParentUserId] IS NOT NULL");
        builder.HasIndex(x => new { x.BranchId, x.Status });
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.PersonalMobile);
        builder.HasIndex(x => new { x.FirstName, x.LastName });
        builder.HasIndex(x => x.Status);
    }
}