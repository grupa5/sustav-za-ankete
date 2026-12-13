using StudentSuerverys.Application.Common.Results;
using StudentSurveys.Core.Constants;

namespace StudentSuerverys.Application.Users.Import;

public static class UserImportErrors
{
    public static readonly Error NoRows =
        Error.Validation("UserImport.NoRows", "Datoteka nema nijedan redak s korisnicima.");

    public static readonly Error TooManyRows =
        Error.Validation("UserImport.TooManyRows", $"Datoteka može imati najviše {UserImportRules.MaxRows} redaka s korisnicima.");

    public static Error MissingColumns(IEnumerable<string> columns) =>
        Error.Validation("UserImport.MissingColumns", $"U prvom retku nedostaju stupci: {string.Join(", ", columns)}.");
}
