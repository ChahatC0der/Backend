using Mapster;
using SchoolERP.Application.Features.Student.DTOs;
using RegistrationEntity = SchoolERP.Domain.Student.Registration.Entities.Registration;
using RegistrationDocumentEntity = SchoolERP.Domain.Student.Registration.Entities.RegistrationDocument;

namespace SchoolERP.Application.Features.Student.Mappings;

public class RegistrationMappingProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<RegistrationEntity, RegistrationLightResponse>()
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

        // ==================== RegistrationDocument ====================
        config.NewConfig<CreateRegistrationDocumentRequest, RegistrationDocumentEntity>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.Status)
            .Ignore(dest => dest.RejectionReason)
            .Ignore(dest => dest.VerifiedBy)
            .Ignore(dest => dest.VerifiedAt)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Registration);

        config.NewConfig<UpdateRegistrationDocumentRequest, RegistrationDocumentEntity>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.RegistrationId)
            .Ignore(dest => dest.VerifiedBy)
            .Ignore(dest => dest.VerifiedAt)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Registration);

        config.NewConfig<PatchRegistrationDocumentRequest, RegistrationDocumentEntity>()
            .Ignore(dest => dest.Id)
            .Ignore(dest => dest.RegistrationId)
            .Ignore(dest => dest.VerifiedBy)
            .Ignore(dest => dest.VerifiedAt)
            .Ignore(dest => dest.CreatedAt)
            .Ignore(dest => dest.UpdatedAt)
            .Ignore(dest => dest.IsDeleted)
            .Ignore(dest => dest.DeletedAt)
            .Ignore(dest => dest.Registration);

        config.NewConfig<RegistrationDocumentEntity, RegistrationDocumentResponse>();
        config.NewConfig<RegistrationDocumentEntity, RegistrationDocumentLightResponse>();
    }
}