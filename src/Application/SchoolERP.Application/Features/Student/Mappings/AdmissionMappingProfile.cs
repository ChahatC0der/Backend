using Mapster;
using SchoolERP.Application.Features.Student.DTOs;
using AdmissionEntity = SchoolERP.Domain.Student.Admission.Entities.Admission;

namespace SchoolERP.Application.Features.Student.Mappings;

public class AdmissionMappingProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<AdmissionEntity, AdmissionLightResponse>()
            .Map(dest => dest.StudentId, src => src.StudentId)
            .Map(dest => dest.StudentFullName,
                src => src.Student != null
                    ? (src.Student.FirstName + " " + (src.Student.LastName ?? "")).Trim()
                    : string.Empty)
            .Map(dest => dest.ParentPrimaryMobile,
                src => src.Student != null && src.Student.Family != null
                    ? src.Student.Family.Parents
                        .Where(p => p.IsPrimary)
                        .Select(p => p.Mobile)
                        .FirstOrDefault()
                    : null);
    }
}