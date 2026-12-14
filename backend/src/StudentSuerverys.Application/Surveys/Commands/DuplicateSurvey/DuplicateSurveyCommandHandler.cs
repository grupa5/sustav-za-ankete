using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.Building;
using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Surveys.Commands.DuplicateSurvey;

public sealed class DuplicateSurveyCommandHandler(IDbContext dbContext, ICurrentUser currentUser, IAuditLogger auditLogger)
    : SurveyCommandHandler<DuplicateSurveyCommand>(dbContext, currentUser, auditLogger)
{
    protected override bool CanChange(Survey survey) => true;

    protected override Result<Survey> Change(Survey survey, DuplicateSurveyCommand command)
    {
        var copy = SurveyBuilder.CopyOf(survey).Build();
        DbContext.Surveys.Add(copy);
        return Result<Survey>.Success(copy);
    }

    protected override AuditEntry AuditEntryFor(User organizer, Survey original, Survey result) =>
        AuditEntries.SurveyDuplicated(organizer, original, result);
}
