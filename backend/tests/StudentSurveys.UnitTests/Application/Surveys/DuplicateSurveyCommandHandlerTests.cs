using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Surveys;
using StudentSuerverys.Application.Surveys.Building;
using StudentSuerverys.Application.Surveys.Commands.DuplicateSurvey;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;
using StudentSurveys.UnitTests.TestSupport;

namespace StudentSurveys.UnitTests.Application.Surveys;

public class DuplicateSurveyCommandHandlerTests : IDisposable
{
    private readonly HandlerTestContext _context = new();

    private DuplicateSurveyCommandHandler Handler(Guid? userId) =>
        new(_context.Db, new FakeCurrentUser(userId), _context.Audit);

    private static Survey Existing(Guid organizerId, SurveyStatus status) =>
        SurveyBuilder.For(organizerId)
            .WithTitle("Izbori")
            .WithStatus(status)
            .WithQuestions(TestSurveys.OneOfEachType())
            .Build();

    [Theory]
    [InlineData(SurveyStatus.Draft)]
    [InlineData(SurveyStatus.Template)]
    [InlineData(SurveyStatus.Active)]
    public async Task Any_own_survey_is_copied_into_a_new_draft(SurveyStatus status)
    {
        var organizer = TestUsers.Admin();
        var source = Existing(organizer.Id, status);
        await _context.SeedAsync(organizer, source);

        var result = await Handler(organizer.Id).Handle(new DuplicateSurveyCommand(source.Id), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(source.Id, result.Value.Id);
        Assert.Equal(SurveyStatus.Draft, result.Value.Status);
        Assert.Equal("Izbori (kopija)", result.Value.Title);
        Assert.Equal(4, result.Value.Questions.Count);
        Assert.Equal(2, await _context.Db.Surveys.CountAsync());
        Assert.Equal(status, (await _context.Db.Surveys.SingleAsync(s => s.Id == source.Id)).Status);
    }

    [Fact]
    public async Task Other_users_survey_returns_not_owner_and_copies_nothing()
    {
        var organizer = TestUsers.Admin();
        var other = TestUsers.Admin("drugi@algebra.hr", "drugi");
        var source = Existing(organizer.Id, SurveyStatus.Active);
        await _context.SeedAsync(organizer, other, source);

        var result = await Handler(other.Id).Handle(new DuplicateSurveyCommand(source.Id), CancellationToken.None);

        Assert.Equal(SurveyErrors.NotOwner, result.Error);
        Assert.Equal(1, await _context.Db.Surveys.CountAsync());
    }

    [Fact]
    public async Task Duplicate_is_written_to_audit_log()
    {
        var organizer = TestUsers.Admin();
        var source = Existing(organizer.Id, SurveyStatus.Active);
        await _context.SeedAsync(organizer, source);

        var result = await Handler(organizer.Id).Handle(new DuplicateSurveyCommand(source.Id), CancellationToken.None);

        var entry = Assert.Single(_context.Audit.Entries);
        Assert.Equal(AuditAction.SurveyDuplicated, entry.Action);
        Assert.Equal(result.Value.Id, entry.TargetId);
        Assert.Equal("Duplicirana anketa „Izbori” u novi nacrt „Izbori (kopija)” (4 pitanja).", entry.Description);
    }

    public void Dispose() => _context.Dispose();
}
