using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.Building;
using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;

public sealed class UpdateSurveyCommandHandler(IDbContext dbContext, ICurrentUser currentUser, IAuditLogger auditLogger)
    : SurveyCommandHandler<UpdateSurveyCommand>(dbContext, currentUser, auditLogger)
{
    protected override Result<Survey> Change(Survey survey, UpdateSurveyCommand command)
    {
        if (command.Status == SurveyStatus.Active && command.Questions.Count == 0)
            return Result<Survey>.Failure(SurveyErrors.NoQuestions);

        SurveyBuilder.For(survey.OrganizerId)
            .WithTitle(command.Title)
            .WithDescription(command.Description)
            .WithStatus(command.Status)
            .WithQuestions(command.Questions)
            .ApplyTo(survey);

        DbContext.Set<Question>().AddRange(survey.Questions);

        return Result<Survey>.Success(survey);
    }

    protected override AuditEntry AuditEntryFor(User organizer, Survey original, Survey result) =>
        AuditEntries.SurveyUpdated(organizer, result);
}
