using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.QuestionTypes;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

public sealed class CreateSurveyCommandHandler(IDbContext dbContext, ICurrentUser currentUser, IAuditLogger auditLogger)
    : ICommandHandler<CreateSurveyCommand, Result<CreateSurveyResponse>>
{
    public async ValueTask<Result<CreateSurveyResponse>> Handle(CreateSurveyCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } organizerId)
            return Result<CreateSurveyResponse>.Failure(AuthErrors.NotAuthenticated);

        if (command.Status == SurveyStatus.Active && command.Questions.Count == 0)
            return Result<CreateSurveyResponse>.Failure(SurveyErrors.NoQuestions);

        var questions = command.Questions
            .Select((q, index) => Question.Create(
                index + 1,
                q.Text,
                q.Type,
                q.IsRequired,
                q.Options ?? [],
                q.ScaleMax))
            .ToList();

        var survey = Survey.Create(organizerId, command.Title, command.Description, command.Status, questions);

        dbContext.Surveys.Add(survey);
        await dbContext.SaveChangesAsync(cancellationToken);

        var organizer = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == organizerId, cancellationToken);
        if (organizer is not null) await auditLogger.LogAsync(AuditEntries.SurveyCreated(organizer, survey));

        return Result<CreateSurveyResponse>.Success(CreateSurveyResponse.FromEntity(survey));
    }
}
