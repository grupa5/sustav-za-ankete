namespace StudentSurveys.Core.Enums;

public enum AuditAction
{
    UserRegistered = 1,

    LoginSucceeded = 2,

    LoginFailed = 3,

    AccountLocked = 4,

    LoginDeniedDeactivated = 5,

    LoggedOut = 6,

    ProfileUpdated = 7,

    PasswordChanged = 8,

    UserRoleChanged = 9,

    SurveyCreated = 10,

    UserImported = 11,

    SurveyUpdated = 12,

    SurveyDuplicated = 13,
}
