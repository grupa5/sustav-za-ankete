using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.Common;

namespace StudentSurveys.Api.Controllers;

// SOLID – S (Single Responsibility): kontroler samo prevodi HTTP u komandu i rezultat u HTTP
// odgovor. Nema poslovne logike ni pristupa bazi.
// SOLID – D (Dependency Inversion): ovisi o ISender (apstrakcija Mediatora), ne o konkretnom
// CreateSurveyCommandHandler-u – handler se može zamijeniti bez diranja kontrolera.
[ApiController]
[Route("api/surveys")]
[Produces("application/json")]
public sealed class SurveysController(ISender sender) : ControllerBase
{
    [HttpPost]
    [HasPermission(Policies.CreateSurveys)]
    [ProducesResponseType<SurveyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(CreateSurveyCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this, response => StatusCode(StatusCodes.Status201Created, response));
    }
}
