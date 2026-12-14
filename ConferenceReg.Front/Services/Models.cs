namespace ConferenceReg.Front.Services;

public record Profile(Guid Id, string Name, string Email, string? Role,
    string? PhoneNumber, string? WorkplaceOrStudyPlace, string? Degree, string? Title,
    string? SpinCode, string[]? Achievements)
{
    public bool IsModerator => Role is null;
    public string Resource => IsModerator ? "moderators" : "participants";
}

public record Section(Guid Id, string Name, DateOnly StartDate, DateOnly EndDate,
    string Status, string? RejectionReason, string? AuthorName)
{
    public string Dates => StartDate == EndDate ? $"{StartDate:dd.MM.yyyy}" : $"{StartDate:dd.MM.yyyy} – {EndDate:dd.MM.yyyy}";
}
public record Material(Guid Id, string FileName, string? FileUri);
public record Invitation(Guid Id, Guid CoSpeakerId, DateTime? ConfirmedAt, string? Name);
public record Paper(Guid Id, Guid SpeakerId, string Name, string Annotation, string? Text,
    string[] Keywords, Material[] Materials, Invitation[] Invitations)
{
    public string? RoleFor(Profile user) => user.Role == "Speaker" && SpeakerId != user.Id
        && Invitations.Any(i => i.CoSpeakerId == user.Id) ? "CoSpeaker" : user.Role;
}
public record Decision(string? Comments);
public record Notice(string Message, DateTime CreatedAt);
public record Certificate(string Number, string? FileUri);
public record Registration(Guid Id, Guid ParticipantId, Guid SectionId, Guid? PaperId, Guid? ModeratorId,
    string ParticipationRole, DateTime? SubmittedAt, string Status, Decision? Response,
    Notice[] Notifications, Certificate? Certificate);

public static class Display
{
    public static string Role(string? role) => role switch
    {
        "Speaker" => "Докладчик", "CoSpeaker" => "Содокладчик", "Listener" => "Слушатель",
        null or "Moderator" => "Модератор", _ => role
    };

    public static string Status(string status) => status switch
    {
        "Draft" => "Черновик", "Submitted" => "Подана", "UnderReview" => "На рассмотрении",
        "Accepted" => "Принята", "Rejected" => "Отклонена",
        "Pending" => "На одобрении", "Approved" => "Одобрена", _ => status
    };

    public static bool WebLink(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
}
