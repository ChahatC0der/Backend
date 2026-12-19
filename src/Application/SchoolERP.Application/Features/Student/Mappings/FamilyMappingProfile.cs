using Mapster;
using SchoolERP.Application.Features.Student.DTOs;
using FamilyEntity = SchoolERP.Domain.Student.Entities.Family;

namespace SchoolERP.Application.Features.Student.Mappings;

public class FamilyMappingProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<CreateFamilyRequest, FamilyEntity>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.TenantId)
            .Ignore(dest => dest.BranchId)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Students)
            .Ignore(dest => dest.Parents);

        config.NewConfig<UpdateFamilyRequest, FamilyEntity>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.TenantId)
            .Ignore(dest => dest.BranchId)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Students)
            .Ignore(dest => dest.Parents);

        config.NewConfig<PatchFamilyRequest, FamilyEntity>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.TenantId)
            .Ignore(dest => dest.BranchId)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Students)
            .Ignore(dest => dest.Parents);

        config.NewConfig<FamilyEntity, FamilyResponse>()
            .Map(dest => dest.PrimaryParentName,
                src => src.Parents
                    .Where(p => p.IsPrimary)
                    .Select(p => (p.FirstName + " " + (p.LastName ?? "")).Trim())
                    .FirstOrDefault())
            .Map(dest => dest.PrimaryParentMobile,
                src => src.Parents
                    .Where(p => p.IsPrimary)
                    .Select(p => p.Mobile)
                    .FirstOrDefault())
            .Map(dest => dest.StudentCount, src => src.Students.Count(s => !s.IsDeleted))
            .Map(dest => dest.ParentCount, src => src.Parents.Count);

        config.NewConfig<FamilyEntity, FamilyLightResponse>()
            .Map(dest => dest.PrimaryParentName,
                src => src.Parents
                    .Where(p => p.IsPrimary)
                    .Select(p => (p.FirstName + " " + (p.LastName ?? "")).Trim())
                    .FirstOrDefault())
            .Map(dest => dest.PrimaryParentMobile,
                src => src.Parents
                    .Where(p => p.IsPrimary)
                    .Select(p => p.Mobile)
                    .FirstOrDefault())
            .Map(dest => dest.StudentCount, src => src.Students.Count(s => !s.IsDeleted));
    }
}