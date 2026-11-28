using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.UnitTests.TestSupport;

public sealed class FakePermissionService : IPermissionService
{
    public IReadOnlyList<string> GetPermissions(UserRole role) => [$"permission-for-{role}"];
}
