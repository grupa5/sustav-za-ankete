using Mediator;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Surveys.Common;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Surveys.Commands.CreateSurvey;

// SOLID – S (Single Responsibility): handler samo vodi tijek slučaja upotrebe
// (tko je organizator → složi anketu → spremi → vrati odgovor). Provjeru oblika zahtjeva radi
// CreateSurveyCommandValidator (pokreće ga ValidationBehavior prije handlera), pravila ankete
// čuva entitet Survey, a HTTP odgovor slaže kontroler.
// SOLID – D (Dependency Inversion): ovisi samo o apstrakcijama IDbContext i ICurrentUser.
// Ne zna da ispod radi PostgreSQL ni da korisnik dolazi iz JWT-a – zato se u unit testu
// mogu podmetnuti InMemory baza i FakeCurrentUser.
public sealed class CreateSurveyCommandHandler(IDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<CreateSurveyCommand, Result<SurveyResponse>>
{
    public async ValueTask<Result<SurveyResponse>> Handle(CreateSurveyCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } organizerId)
            return Result<SurveyResponse>.Failure(AuthErrors.NotAuthenticated);

        if (command.Status == SurveyStatus.Active && command.Questions.Count == 0)
            return Result<SurveyResponse>.Failure(SurveyErrors.NoQuestions);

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

        return Result<SurveyResponse>.Success(SurveyResponse.FromEntity(survey));
    }
}
