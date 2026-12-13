using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.Users.Commands.ChangeUserRole;
using StudentSuerverys.Application.Users.Commands.ImportUsers;
using StudentSuerverys.Application.Users.Commands.UpdateCurrentUser;
using StudentSuerverys.Application.Users.Common;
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

    [HttpPut("me")]
    [HasPermission(Policies.EditOwnProfile)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCurrentUser(UpdateCurrentUserCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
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

    [HttpPut("{id:guid}/role")]
    [HasPermission(Policies.ManageUserRoles)]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeRole(Guid id, ChangeUserRoleRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(request.ToCommand(id), cancellationToken);
        return result.ToActionResult(this, Ok);
    }

    [HttpPost("import")]
    [HasPermission(Policies.ImportUsers)]
    [ProducesResponseType<ImportUsersResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Import(ImportUsersCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this, Ok);
    }
}
