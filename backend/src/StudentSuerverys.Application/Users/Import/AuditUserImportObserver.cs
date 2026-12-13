using StudentSuerverys.Application.AuditLogs;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSurveys.Core.Entities;

namespace StudentSuerverys.Application.Users.Import;

public sealed class AuditUserImportObserver(IAuditLogger auditLogger, User admin) : IUserImportObserver
{
    public ValueTask UserImportedAsync(ImportedUser user) =>
        auditLogger.LogAsync(AuditEntries.UserImported(admin, user.User));

    public ValueTask RowRejectedAsync(RejectedUserRow row) => ValueTask.CompletedTask;
}
