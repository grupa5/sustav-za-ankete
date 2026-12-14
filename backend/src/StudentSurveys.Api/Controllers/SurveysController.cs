using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.Surveys.Commands.CreateSurvey;
using StudentSuerverys.Application.Surveys.Commands.DuplicateSurvey;
using StudentSuerverys.Application.Surveys.Commands.UpdateSurvey;
using StudentSuerverys.Application.Surveys.Common;
using StudentSuerverys.Application.Surveys.Queries.GetMySurveys;
using StudentSuerverys.Application.Surveys.Queries.GetSurvey;

namespace StudentSurveys.Api.Controllers;

[ApiController]
[Route("api/surveys")]
[Produces("application/json")]
public sealed class SurveysController(ISender sender) : ControllerBase
{
    [HttpPost]
    [HasPermission(Policies.CreateSurveys)]
    [ProducesResponseType<CreateSurveyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(CreateSurveyCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this, response => StatusCode(StatusCodes.Status201Created, response));
    }

    [HttpGet("mine")]
    [HasPermission(Policies.CreateSurveys)]
    [ProducesResponseType<GetMySurveysResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetMySurveysQuery(), cancellationToken);
        return result.ToActionResult(this, Ok);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Policies.CreateSurveys)]
    [ProducesResponseType<SurveyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSurveyQuery(id), cancellationToken);
        return result.ToActionResult(this, Ok);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Policies.CreateSurveys)]
    [ProducesResponseType<SurveyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, UpdateSurveyRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(request.ToCommand(id), cancellationToken);
        return result.ToActionResult(this, Ok);
    }

    [HttpPost("{id:guid}/duplicate")]
    [HasPermission(Policies.CreateSurveys)]
    [ProducesResponseType<SurveyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Duplicate(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DuplicateSurveyCommand(id), cancellationToken);
        return result.ToActionResult(this, response => StatusCode(StatusCodes.Status201Created, response));
    }
}
