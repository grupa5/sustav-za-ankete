using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.Users.Queries.GetCurrentUser;
using StudentSuerverys.Application.Users.Queries.GetUsers;

namespace StudentSurveys.Api.Controllers;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
public sealed class UsersController(ISender sender) : ControllerBase
{
    [HttpGet("me")]
    [HasPermission(Policies.ViewOwnProfile)]
    [ProducesResponseType<GetCurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCurrentUserQuery(), cancellationToken);
        return result.ToActionResult(this, Ok);
    }

    [HttpGet]
    [HasPermission(Policies.ViewUsers)]
    [ProducesResponseType<GetUsersResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetUsersQuery(), cancellationToken);
        return result.ToActionResult(this, Ok);
    }
}
