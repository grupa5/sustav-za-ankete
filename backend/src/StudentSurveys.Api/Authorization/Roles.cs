using StudentSurveys.Core.Enums;

namespace StudentSurveys.Api.Authorization;

public static class Roles
{
    private static readonly UserRole[] AllRoles = [UserRole.Student, UserRole.StudentAssociationMember, UserRole.Admin];

    public static readonly IReadOnlyDictionary<string, UserRole[]> RolesByPolicy =
        new Dictionary<string, UserRole[]>
        {
            [Policies.ViewOwnProfile] = AllRoles,
            [Policies.EditOwnProfile] = AllRoles,
            [Policies.ChangeOwnPassword] = AllRoles,

            [Policies.ViewUsers] = [UserRole.Admin],
            [Policies.ManageUserRoles] = [UserRole.Admin],
            [Policies.ImportUsers] = [UserRole.Admin],

            [Policies.ViewAuditLogs] = [UserRole.Admin],

            [Policies.ViewSurveys] = AllRoles,
            [Policies.CreateSurveys] = [UserRole.StudentAssociationMember, UserRole.Admin],
            [Policies.ManageSurveys] = [UserRole.StudentAssociationMember, UserRole.Admin],
            [Policies.VoteInSurveys] = [UserRole.Student, UserRole.StudentAssociationMember],
            [Policies.ViewSurveyResults] = AllRoles,
        };

    public static IReadOnlyList<string> ForRole(UserRole role) =>
        RolesByPolicy
            .Where(p => p.Value.Contains(role))
            .Select(p => p.Key)
            .Order()
            .ToList();
}
