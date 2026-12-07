using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.Password.Commands.ChangePassword;

namespace StudentSurveys.Api.Controllers;

[ApiController]
[Route("api/users/me/password")]
[Produces("application/json")]
public sealed class PasswordController(ISender sender) : ControllerBase
{
    [HttpPut]
    [HasPermission(Policies.ChangeOwnPassword)]
    [ProducesResponseType<ChangePasswordResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this, response => Ok(response));
    }
}
