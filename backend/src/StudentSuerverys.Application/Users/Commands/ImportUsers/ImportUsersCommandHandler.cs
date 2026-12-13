using Mediator;
using Microsoft.EntityFrameworkCore;
using StudentSuerverys.Application.Auth;
using StudentSuerverys.Application.Common.Interfaces;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Import;
using StudentSurveys.Core.Constants;
using StudentSurveys.Core.Entities;
using StudentSurveys.Core.Exceptions;

namespace StudentSuerverys.Application.Users.Commands.ImportUsers;

public sealed class ImportUsersCommandHandler(
    IDbContext dbContext,
    ICurrentUser currentUser,
    IPasswordService passwordService,
    IUserImportReader reader,
    IAuditLogger auditLogger)
    : ICommandHandler<ImportUsersCommand, Result<ImportUsersResponse>>
{
    private const int UsernameBaseMaxLength = UserRules.UsernameMaxLength - 4;

    public async ValueTask<Result<ImportUsersResponse>> Handle(ImportUsersCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } adminId)
            return Result<ImportUsersResponse>.Failure(AuthErrors.NotAuthenticated);

        var admin = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == adminId, cancellationToken);
        if (admin is null)
            return Result<ImportUsersResponse>.Failure(AuthErrors.NotAuthenticated);

        var read = reader.Read(command.Content);
        if (read.IsFailure)
            return Result<ImportUsersResponse>.Failure(read.Error);

        var rows = read.Value;
        if (rows.Count == 0)
            return Result<ImportUsersResponse>.Failure(UserImportErrors.NoRows);
        if (rows.Count > UserImportRules.MaxRows)
            return Result<ImportUsersResponse>.Failure(UserImportErrors.TooManyRows);

        var report = new UserImportReportBuilder();
        var notifier = new UserImportNotifier();
        notifier.Subscribe(report);
        notifier.Subscribe(new AuditUserImportObserver(auditLogger, admin));

        var known = await KnownValues.LoadAsync(dbContext, rows, cancellationToken);
        var imported = new List<ImportedUser>();

        foreach (var row in rows)
        {
            var email = row.Email.ToLowerInvariant();
            var problem = UserImportRowChecks.FindProblem(row) ?? known.FindDuplicate(email, row.Jmbag);
            if (problem is not null)
            {
                await notifier.RowRejectedAsync(new RejectedUserRow(row.LineNumber, row.Email, problem));
                continue;
            }

            var username = await FreeUsernameAsync(email, known, cancellationToken);
            var temporaryPassword = TemporaryPassword.Generate();

            User user;
            try
            {
                user = User.Create(email, username, row.FirstName, row.LastName, row.Jmbag,
                    passwordService.HashPassword(temporaryPassword), row.Role!.Value);
            }
            catch (DomainException)
            {
                await notifier.RowRejectedAsync(new RejectedUserRow(row.LineNumber, row.Email, "Podaci u retku nisu ispravni."));
                continue;
            }

            dbContext.Users.Add(user);
            known.Remember(row.LineNumber, email, row.Jmbag, username);
            imported.Add(new ImportedUser(row.LineNumber, user, temporaryPassword));
        }

        if (imported.Count > 0)
            await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var user in imported)
        {
            await notifier.UserImportedAsync(user);
        }

        return Result<ImportUsersResponse>.Success(report.Build());
    }

    private async Task<string> FreeUsernameAsync(string email, KnownValues known, CancellationToken cancellationToken)
    {
        var baseName = UsernameBase(email);
        var candidate = baseName;

        for (var number = 2;
             known.IsUsernameTaken(candidate)
             || await dbContext.Users.AnyAsync(u => u.Username == candidate, cancellationToken);
             number++)
        {
            candidate = $"{baseName}{number}";
        }

        return candidate;
    }

    private static string UsernameBase(string email)
    {
        var localPart = email[..email.IndexOf('@')];
        var cleaned = new string(localPart.Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-').ToArray());

        if (cleaned.Length < UserRules.UsernameMinLength)
            cleaned = $"{cleaned}.korisnik".TrimStart('.');

        return cleaned.Length > UsernameBaseMaxLength ? cleaned[..UsernameBaseMaxLength] : cleaned;
    }

    private sealed class KnownValues(HashSet<string> existingEmails, HashSet<string> existingJmbags)
    {
        private readonly Dictionary<string, int> _importedEmails = [];
        private readonly Dictionary<string, int> _importedJmbags = [];
        private readonly HashSet<string> _importedUsernames = [];

        public static async Task<KnownValues> LoadAsync(
            IDbContext dbContext,
            IReadOnlyList<UserImportRow> rows,
            CancellationToken cancellationToken)
        {
            var emails = rows.Select(r => r.Email.ToLowerInvariant()).Distinct().ToList();
            var jmbags = rows.Where(r => r.Jmbag is not null).Select(r => r.Jmbag!).Distinct().ToList();

            var existingEmails = await dbContext.Users
                .Where(u => emails.Contains(u.Email))
                .Select(u => u.Email)
                .ToListAsync(cancellationToken);

            var existingJmbags = await dbContext.Users
                .Where(u => u.Jmbag != null && jmbags.Contains(u.Jmbag))
                .Select(u => u.Jmbag!)
                .ToListAsync(cancellationToken);

            return new KnownValues(existingEmails.ToHashSet(), existingJmbags.ToHashSet());
        }

        public string? FindDuplicate(string email, string? jmbag)
        {
            if (existingEmails.Contains(email))
                return "Korisnik s ovim emailom već postoji.";
            if (_importedEmails.TryGetValue(email, out var emailLine))
                return $"Email se ponavlja – već je uvezen u retku {emailLine}.";

            if (jmbag is null)
                return null;

            if (existingJmbags.Contains(jmbag))
                return "Korisnik s ovim JMBAG-om već postoji.";
            if (_importedJmbags.TryGetValue(jmbag, out var jmbagLine))
                return $"JMBAG se ponavlja – već je uvezen u retku {jmbagLine}.";

            return null;
        }

        public bool IsUsernameTaken(string username) => _importedUsernames.Contains(username);

        public void Remember(int line, string email, string? jmbag, string username)
        {
            _importedEmails[email] = line;
            if (jmbag is not null)
                _importedJmbags[jmbag] = line;
            _importedUsernames.Add(username);
        }
    }
}
