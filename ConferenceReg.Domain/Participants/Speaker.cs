using ConferenceReg.Domain.Papers;

namespace ConferenceReg.Domain.Participants;

public sealed class Speaker(string name, string email, string passwordHash)
    : ConferenceParticipant(name, email, passwordHash)
{
    public Paper CreatePaper(string name, string annotation, IEnumerable<string> keywords, string? text = null)
        => new(this, name, annotation, keywords, text);

    public void UpdatePaper(Paper paper, string name, string annotation, IEnumerable<string> keywords, string? text)
    {
        EnsureAuthor(paper);
        paper.Update(name, annotation, keywords, text);
    }

    public Invitation AddCoSpeaker(Paper paper, Speaker coSpeaker)
    {
        EnsureAuthor(paper);
        return paper.Invite(coSpeaker);
    }

    public void ConfirmParticipation(Invitation invitation)
    {
        if (invitation.CoSpeakerId != Id)
            throw new DomainConflictException("Приглашение адресовано другому докладчику.");
        invitation.Confirm();
    }

    public Material AddMaterial(Paper paper, string fileName, Uri? fileUri)
    {
        EnsureAuthor(paper);
        return paper.AddMaterial(fileName, fileUri);
    }

    public void UpdateMaterial(Paper paper, Guid materialId, string fileName, Uri? fileUri)
    {
        EnsureAuthor(paper);
        paper.UpdateMaterial(materialId, fileName, fileUri);
    }

    private void EnsureAuthor(Paper paper)
    {
        if (paper.SpeakerId != Id)
            throw new DomainConflictException("Изменить доклад может только его автор.");
    }
}
