using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.Password.Commands.ChangePassword;

namespace StudentSurveys.Api.Controllers;

// SOLID – S (Single Responsibility): kontroler samo prevodi HTTP zahtjev u ChangePasswordCommand i rezultat u HTTP odgovor; ne sadrži nikakvu logiku lozinki.
// SOLID – D (Dependency Inversion): ovisi o ISender apstrakciji, a ne o konkretnom handleru.
[ApiController]
[Route("api/users/me/password")]
[Produces("application/json")]
public sealed class PasswordController(ISender sender) : ControllerBase
{
    [HttpPut]
    [HasPermission(Policies.ChangeOwnPassword)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.ToActionResult(this, _ => NoContent());
    }
}
