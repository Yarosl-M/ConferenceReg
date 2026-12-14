using System.ComponentModel.DataAnnotations;

namespace ConferenceReg.Api.Contracts;

// Старые клиенты раздела 4 передают идентификатор секции как conferenceId.
public sealed record DraftRequest(Guid? SectionId, Guid? PaperId = null, Guid? ConferenceId = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if ((SectionId ?? ConferenceId) is null || (SectionId != null && ConferenceId != null && SectionId != ConferenceId))
            yield return new ValidationResult("Укажите одну секцию конференции.");
    }

    public Guid GetSectionId() => SectionId ?? ConferenceId.GetValueOrDefault();
}
public sealed record RejectionRequest([Required] string Reason);
public sealed record CertificateRequest([Required] string Number, [Required] Uri FileUri);
