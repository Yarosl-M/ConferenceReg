using System.ComponentModel.DataAnnotations;

namespace ConferenceReg.Contracts;

public record Credentials([Required, EmailAddress, MaxLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public record Registration([Required] Credentials Login, [Required, StringLength(120, MinimumLength = 2)] string Name,
    [Required] string Role, [Required, MaxLength(160)] string Workplace,
    [Required, Phone, MaxLength(32)] string Phone, [MaxLength(120)] string? Degree, [MaxLength(120)] string? Title);

public record Profile(string Name, string Email, string Role);
public record SectionInfo(Guid Id, string Name, string Place, DateTime Start, DateTime End);
public record Guest([Required, MaxLength(120)] string Name, [Required, EmailAddress, MaxLength(254)] string Email);
public record Draft(Guid SectionId, [MaxLength(240)] string? Title, [MaxLength(3000)] string? Annotation,
    [Required, MaxLength(20)] Guest[] Guests);
public record InvitationInfo(string Name, string Email, Guid Code, bool Confirmed);
public record Decision(string Result, string? Comment, DateTime Created);
public record ApplicationInfo(Guid Id, string Name, string Role, string Status, Guid SectionId, string Section,
    string? Title, string? Annotation, InvitationInfo[] Invitations, Decision[] Decisions, string? Certificate,
    bool CanReview);
public record Review([MaxLength(1500)] string? Comment);
public record Token(string AccessToken);
