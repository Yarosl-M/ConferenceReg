using ConferenceReg.Domain.Participants;

namespace ConferenceReg.Domain.Papers;

public sealed class Paper : IAggregateRoot
{
    private readonly List<Invitation> _invitations = [];
    private readonly List<Material> _materials = [];
    private List<string> _keywords = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SpeakerId { get; private set; }
    public string Name { get; private set; } = null!;
    public string Annotation { get; private set; } = null!;
    public string? Text { get; private set; }
    public IReadOnlyList<string> Keywords => _keywords.AsReadOnly();
    public IReadOnlyCollection<Invitation> Invitations => _invitations.AsReadOnly();
    public IReadOnlyCollection<Material> Materials => _materials.AsReadOnly();

    private Paper() { }

    internal Paper(Speaker speaker, string name, string annotation, IEnumerable<string> keywords, string? text)
    {
        SpeakerId = speaker.Id;
        Update(name, annotation, keywords, text);
    }

    internal void Update(string name, string annotation, IEnumerable<string> keywords, string? text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(annotation);
        _keywords = keywords.ToList();
        Name = name;
        Annotation = annotation;
        Text = text;
    }

    internal bool HasInvitation(Guid participantId)
        => _invitations.Any(i => i.CoSpeakerId == participantId);

    internal Invitation Invite(Speaker coSpeaker)
    {
        if (coSpeaker.Id == SpeakerId)
            throw new DomainConflictException("Автор не может пригласить себя в свой доклад.");
        if (HasInvitation(coSpeaker.Id))
            throw new DomainConflictException("Содокладчик уже приглашён.");

        var invitation = new Invitation(coSpeaker.Id);
        _invitations.Add(invitation);
        return invitation;
    }

    internal Material AddMaterial(string fileName, Uri? fileUri)
    {
        var material = new Material(fileName, fileUri);
        _materials.Add(material);
        return material;
    }

    internal void UpdateMaterial(Guid materialId, string fileName, Uri? fileUri)
    {
        var material = _materials.SingleOrDefault(m => m.Id == materialId)
            ?? throw new DomainConflictException("Материал не принадлежит докладу.");

        material.Update(fileName, fileUri);
    }
}
