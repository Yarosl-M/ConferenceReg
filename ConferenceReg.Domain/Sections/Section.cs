using ConferenceReg.Domain.Participants;

namespace ConferenceReg.Domain.Sections;

public enum SectionStatus { Pending, Approved, Rejected }

public sealed class Section : IAggregateRoot
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public SectionStatus Status { get; private set; }
    public Guid? ProposedById { get; private set; }
    public Guid? ReviewedById { get; private set; }
    public string? RejectionReason { get; private set; }

    private Section() { }

    public static Section Propose(Speaker author, string name, DateOnly startDate, DateOnly endDate)
    {
        var section = new Section { ProposedById = author.Id, Status = SectionStatus.Pending };
        section.Update(name, startDate, endDate);
        return section;
    }

    public static Section Publish(Moderator moderator, string name, DateOnly startDate, DateOnly endDate)
    {
        var section = new Section { ReviewedById = moderator.Id, Status = SectionStatus.Approved };
        section.Update(name, startDate, endDate);
        return section;
    }

    public static Section CreatePublished(string name, DateOnly startDate, DateOnly endDate)
    {
        var section = new Section { Status = SectionStatus.Approved };
        section.Update(name, startDate, endDate);
        return section;
    }

    public void Approve(Moderator moderator) => Decide(moderator, SectionStatus.Approved, null);

    public void Reject(Moderator moderator, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Decide(moderator, SectionStatus.Rejected, reason.Trim());
    }

    private void Decide(Moderator moderator, SectionStatus decision, string? reason)
    {
        if (Status != SectionStatus.Pending)
            throw new DomainConflictException("По этой секции уже принято решение.");
        ReviewedById = moderator.Id;
        Status = decision;
        RejectionReason = reason;
    }

    public void Update(string name, DateOnly startDate, DateOnly endDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (endDate < startDate)
            throw new ArgumentException("Дата окончания секции раньше даты начала.", nameof(endDate));

        Name = name;
        StartDate = startDate;
        EndDate = endDate;
    }
}
