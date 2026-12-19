using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SchoolERP.Domain.Student.Entities;
using SchoolERP.Infrastructure.Persistence.Configurations.Common;

namespace SchoolERP.Infrastructure.Persistence.Configurations.Student;

public class FamilyConfiguration : BaseBranchOnlyEntityConfiguration<Family>
{
    public override void Configure(EntityTypeBuilder<Family> builder)
    {
        base.Configure(builder);

        builder.ToTable("Families");

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.FamilyUserId).IsRequired(false);

        builder.HasIndex(x => new { x.TenantId, x.BranchId });
        builder.HasIndex(x => x.FamilyUserId)
            .HasDatabaseName("UQ_Families_FamilyUserId")
            .IsUnique()
            .HasFilter("[FamilyUserId] IS NOT NULL AND [IsDeleted] = 0");
    }
}