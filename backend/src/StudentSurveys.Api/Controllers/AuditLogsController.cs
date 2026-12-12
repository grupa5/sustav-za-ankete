using Mediator;
using Microsoft.AspNetCore.Mvc;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Api.Common;
using StudentSuerverys.Application.AuditLogs.Queries.GetAuditLogs;

namespace StudentSurveys.Api.Controllers;

[ApiController]
[Route("api/audit-logs")]
[Produces("application/json")]
public sealed class AuditLogsController(ISender sender) : ControllerBase
{
    /// <summary>The audit trail, newest first, filtered by user, action and period.</summary>
    [HttpGet]
    [HasPermission(Policies.ViewAuditLogs)]
    [ProducesResponseType<GetAuditLogsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get([FromQuery] GetAuditLogsQuery query, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToActionResult(this, Ok);
    }
}
