using StudentSurveys.Core.Enums;

namespace StudentSuerverys.Application.Common.Interfaces;

public interface IPermissionService
{
    IReadOnlyList<string> GetPermissions(UserRole role);
}
