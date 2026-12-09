using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;
using SchoolERP.Infrastructure.Persistence.Configurations.Common;

namespace SchoolERP.Infrastructure.Persistence.Configurations.Student.Registration;

public class RegistrationConfiguration : BaseBranchOnlyEntityConfiguration<RegistrationEntity>
{
    public override void Configure(EntityTypeBuilder<RegistrationEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable("Registrations");

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.StudentId).IsRequired();
        builder.Property(x => x.RegistrationNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => x.RegistrationNumber).IsUnique();

        builder.Property(x => x.Source).HasMaxLength(50);

        builder.Property(x => x.RegistrationFeeAmount).HasColumnType("decimal(12,2)");
        builder.Property(x => x.RegistrationFeePaymentMode).HasMaxLength(20);

        builder.Property(x => x.InterviewMode).HasMaxLength(20);
        builder.Property(x => x.InterviewResult).HasMaxLength(20);
        builder.Property(x => x.InterviewFeedback).HasColumnType("nvarchar(max)");

        builder.Property(x => x.RejectionReason).HasColumnType("nvarchar(max)");

        builder.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue("draft");

        builder.HasOne(x => x.Student)
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.NoAction);

        // Indexes
        builder.HasIndex(x => new { x.BranchId, x.Status });
        builder.HasIndex(x => new { x.ClassId, x.AcademicYearId });
        builder.HasIndex(x => x.EnquiryId).HasFilter("[EnquiryId] IS NOT NULL");
        builder.HasIndex(x => x.ApprovedBy).HasFilter("[ApprovedBy] IS NOT NULL");
        builder.HasIndex(x => x.StudentId);
    }
}