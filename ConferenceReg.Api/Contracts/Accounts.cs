using System.ComponentModel.DataAnnotations;
using ConferenceReg.Domain.Participants;

namespace ConferenceReg.Api.Contracts;

public class ProfileRequest
{
    [Required] public required string Name { get; init; }
    [Required, EmailAddress] public required string Email { get; init; }
}

public sealed class CreateModeratorRequest : ProfileRequest
{
    [Required] public required string Password { get; init; }
}

public sealed record ModeratorDto(Guid Id, string Name, string Email)
{
    public static ModeratorDto From(Moderator m) => new(m.Id, m.Name, m.Email);
}

public class ParticipantProfileRequest : ProfileRequest
{
    public string? PhoneNumber { get; init; }
    public string? WorkplaceOrStudyPlace { get; init; }
    public string? Degree { get; init; }
    public string? Title { get; init; }
    public string? SpinCode { get; init; }
    public string[] Achievements { get; init; } = [];

    public void ApplyTo(ConferenceParticipant participant)
    {
        participant.UpdateProfile(Name, Email, PhoneNumber);
        participant.UpdateQualifications(WorkplaceOrStudyPlace, Degree, Title, SpinCode, Achievements);
    }
}

public enum ParticipantRole { Speaker, Listener }

public sealed class CreateParticipantRequest : ParticipantProfileRequest
{
    public required ParticipantRole Role { get; init; }
    [Required] public required string Password { get; init; }
}

public sealed record ParticipantDto(Guid Id, ParticipantRole Role, string Name, string Email,
    string? PhoneNumber, string? WorkplaceOrStudyPlace, string? Degree, string? Title,
    string? SpinCode, IReadOnlyList<string> Achievements)
{
    public static ParticipantDto From(ConferenceParticipant p) => new(p.Id, p switch
    {
        Speaker => ParticipantRole.Speaker,
        Listener => ParticipantRole.Listener,
        _ => throw new InvalidOperationException()
    }, p.Name, p.Email, p.PhoneNumber, p.WorkplaceOrStudyPlace, p.Degree, p.Title, p.SpinCode, p.Achievements);
}
