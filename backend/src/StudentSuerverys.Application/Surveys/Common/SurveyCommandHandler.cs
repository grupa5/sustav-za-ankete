using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Surveys.Common;

public abstract class SurveyCommandHandler<TCommand>(IDbContext dbContext, ICurrentUser currentUser, IAuditLogger auditLogger)
    : ICommandHandler<TCommand, Result<SurveyResponse>>
    where TCommand : ISurveyCommand
{
    protected IDbContext DbContext { get; } = dbContext;

    public async ValueTask<Result<SurveyResponse>> Handle(TCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
            return Result<SurveyResponse>.Failure(AuthErrors.NotAuthenticated);

        var survey = await DbContext.Surveys
            .Include(s => s.Questions).ThenInclude(q => q.Options)
            .SingleOrDefaultAsync(s => s.Id == command.SurveyId, cancellationToken);

        if (survey is null)
            return Result<SurveyResponse>.Failure(SurveyErrors.NotFound);

        if (survey.OrganizerId != userId)
            return Result<SurveyResponse>.Failure(SurveyErrors.NotOwner);

        if (!CanChange(survey))
            return Result<SurveyResponse>.Failure(SurveyErrors.NotEditable);

        var changed = Change(survey, command);
        if (changed.IsFailure)
            return Result<SurveyResponse>.Failure(changed.Error);

        await DbContext.SaveChangesAsync(cancellationToken);

        var organizer = await DbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (organizer is not null) await auditLogger.LogAsync(AuditEntryFor(organizer, survey, changed.Value));

        return Result<SurveyResponse>.Success(SurveyResponse.FromEntity(changed.Value));
    }

    protected virtual bool CanChange(Survey survey) => survey.IsEditable;

    protected abstract Result<Survey> Change(Survey survey, TCommand command);

    protected abstract AuditEntry AuditEntryFor(User organizer, Survey original, Survey result);
}
