namespace StudentSurveys.Api.Authorization;

public static class Policies
{
    public const string ViewOwnProfile = "profile.view-own";
    public const string EditOwnProfile = "profile.edit-own";
    public const string ChangeOwnPassword = "profile.change-password";

    public const string ViewUsers = "users.view";
    public const string ManageUserRoles = "users.manage-roles";
    public const string ImportUsers = "users.import";

    public const string ViewAuditLogs = "audit-logs.view";

    public const string ViewSurveys = "surveys.view";
    public const string CreateSurveys = "surveys.create";
    public const string ManageSurveys = "surveys.manage";
    public const string VoteInSurveys = "surveys.vote";
    public const string ViewSurveyResults = "surveys.view-results";
}
