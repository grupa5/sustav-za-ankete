using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.Core.Exceptions;

namespace StudentSurveys.UnitTests.Domain;

public class AuditLogTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Records_all_fields()
    {
        var actor = Guid.NewGuid();
        var target = Guid.NewGuid();

        var log = AuditLog.Record(Now, AuditAction.UserRoleChanged, actor, " Ivo Ivić ", "ivo@algebra.hr", target, "Ana Anić", "Opis.");

        Assert.Equal(Now, log.OccurredAt);
        Assert.Equal(AuditAction.UserRoleChanged, log.Action);
        Assert.Equal(actor, log.ActorId);
        Assert.Equal("Ivo Ivić", log.ActorName);
        Assert.Equal(target, log.TargetId);
        Assert.Equal("Ana Anić", log.TargetName);
        Assert.NotEqual(Guid.Empty, log.Id);
    }

    [Fact]
    public void Overlong_values_are_shortened_instead_of_rejected()
    {
        var log = AuditLog.Record(Now, AuditAction.LoginFailed, null, "Nepoznat korisnik",
            new string('a', 500) + "@x.hr", null, null, new string('d', 2000));

        Assert.Equal(AuditLogRules.NameMaxLength, log.ActorEmail!.Length);
        Assert.Equal(AuditLogRules.DescriptionMaxLength, log.Description.Length);
        Assert.EndsWith("…", log.Description);
    }

    [Fact]
    public void Description_is_required()
    {
        Assert.Throws<DomainException>(() =>
            AuditLog.Record(Now, AuditAction.LoginFailed, null, "Netko", null, null, null, " "));
    }

    [Fact]
    public void Unknown_action_is_rejected()
    {
        Assert.Throws<DomainException>(() =>
            AuditLog.Record(Now, (AuditAction)999, null, "Netko", null, null, null, "Opis."));
    }
}
