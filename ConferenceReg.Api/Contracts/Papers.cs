using System.ComponentModel.DataAnnotations;
using ConferenceReg.Domain.Papers;

namespace ConferenceReg.Api.Contracts;

public record PaperRequest([Required] string Name, [Required] string Annotation,
    string[]? Keywords = null, string? Text = null);

public sealed record CreatePaperRequest([Required] string Name, [Required] string Annotation,
    string[]? Keywords = null, string? Text = null, string[]? CoSpeakers = null)
    : PaperRequest(Name, Annotation, Keywords, Text);

public sealed record MaterialRequest([Required] string FileName, [Required] Uri FileUri);
public sealed record InvitationRequest(Guid? CoSpeakerId = null, string? Speaker = null);
public sealed record InvitationDto(Guid Id, Guid CoSpeakerId, DateTime InvitedAt, DateTime? ConfirmedAt, string? Name);

public sealed record PaperDto(Guid Id, Guid SpeakerId, string Name, string Annotation, string? Text,
    IReadOnlyList<string> Keywords, IReadOnlyCollection<Material> Materials, IEnumerable<InvitationDto> Invitations)
{
    public static PaperDto From(Paper paper, Guid? participantId, IReadOnlyDictionary<Guid, string>? names = null) =>
        new(paper.Id, paper.SpeakerId, paper.Name, paper.Annotation, paper.Text, paper.Keywords, paper.Materials,
            paper.Invitations
                .Where(i => participantId is null || participantId == paper.SpeakerId || i.CoSpeakerId == participantId)
                .Select(i => new InvitationDto(i.Id, i.CoSpeakerId, i.InvitedAt, i.ConfirmedAt,
                    names?.GetValueOrDefault(i.CoSpeakerId))));
}
