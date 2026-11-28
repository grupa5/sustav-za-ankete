using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.Api.Authorization;

public sealed class PermissionService : IPermissionService
{
    public IReadOnlyList<string> GetPermissions(UserRole role) => Roles.ForRole(role);
}
