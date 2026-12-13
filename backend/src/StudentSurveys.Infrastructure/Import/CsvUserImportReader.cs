using Microsoft.VisualBasic.FileIO;
using StudentSuerverys.Application.Common.Results;
using StudentSuerverys.Application.Users.Import;
using StudentSurveys.Core.Enums;

namespace StudentSurveys.Infrastructure.Import;

public sealed class CsvUserImportReader : IUserImportReader
{
    private static readonly string[] RequiredColumns = ["email", "ime", "prezime", "jmbag", "uloga"];

    private static readonly Dictionary<string, UserRole> RolesByCsvName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["student"] = UserRole.Student,
        ["organizator"] = UserRole.StudentAssociationMember,
        ["član udruge"] = UserRole.StudentAssociationMember,
        ["clan udruge"] = UserRole.StudentAssociationMember,
        ["član studentske udruge"] = UserRole.StudentAssociationMember,
        ["clan studentske udruge"] = UserRole.StudentAssociationMember,
        ["administrator"] = UserRole.Admin,
        ["admin"] = UserRole.Admin,
    };

    public Result<IReadOnlyList<UserImportRow>> Read(string content)
    {
        var lines = content.TrimStart('﻿').ReplaceLineEndings("\n").Split('\n');

        var headerIndex = Array.FindIndex(lines, line => line.Trim().Length > 0);
        if (headerIndex < 0)
            return Result<IReadOnlyList<UserImportRow>>.Success([]);

        var delimiter = DetectDelimiter(lines[headerIndex]);
        var header = SplitLine(lines[headerIndex], delimiter).Select(h => h.ToLowerInvariant()).ToList();

        var missing = RequiredColumns.Where(column => !header.Contains(column)).ToList();
        if (missing.Count > 0)
            return Result<IReadOnlyList<UserImportRow>>.Failure(UserImportErrors.MissingColumns(missing));

        var rows = new List<UserImportRow>();
        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0)
                continue;

            var fields = SplitLine(lines[i], delimiter);
            string Field(string column)
            {
                var index = header.IndexOf(column);
                return index < fields.Length ? fields[index] : "";
            }

            var jmbag = Field("jmbag");
            var roleText = Field("uloga");

            rows.Add(new UserImportRow(
                LineNumber: i + 1,
                Email: Field("email"),
                FirstName: Field("ime"),
                LastName: Field("prezime"),
                Jmbag: jmbag.Length == 0 ? null : jmbag,
                Role: RolesByCsvName.TryGetValue(roleText, out var role) ? role : null,
                RoleText: roleText));
        }

        return Result<IReadOnlyList<UserImportRow>>.Success(rows);
    }

    private static string DetectDelimiter(string headerLine) =>
        headerLine.Count(c => c == ';') > headerLine.Count(c => c == ',') ? ";" : ",";

    private static string[] SplitLine(string line, string delimiter)
    {
        using var parser = new TextFieldParser(new StringReader(line))
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = true,
        };
        parser.SetDelimiters(delimiter);

        try
        {
            return parser.ReadFields() ?? [];
        }
        catch (MalformedLineException)
        {
            return line.Split(delimiter).Select(field => field.Trim().Trim('"')).ToArray();
        }
    }
}
