using System.Reflection;
using StudentSurveys.Api.Authorization;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.IntegrationTests.Authorization;

public class PolicyConfigurationTests
{
    private static IEnumerable<string> AllPolicyNames() =>
        typeof(Policies)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()!);

    [Fact]
    public void Every_policy_has_roles_assigned()
    {
        foreach (var policy in AllPolicyNames())
        {
            Assert.True(Roles.RolesByPolicy.TryGetValue(policy, out var roles), $"Policy '{policy}' is missing in Roles.");
            Assert.NotEmpty(roles);
        }
    }

    [Fact]
    public void Roles_map_contains_only_defined_policies()
    {
        Assert.Subset(AllPolicyNames().ToHashSet(), Roles.RolesByPolicy.Keys.ToHashSet());
    }

    [Fact]
    public void Every_role_can_view_own_profile()
    {
        foreach (var role in Enum.GetValues<UserRole>())
        {
            Assert.Contains(Policies.ViewOwnProfile, Roles.ForRole(role));
        }
    }
}
