using StudentSuerverys.Application.Users.Import;
using StudentSurveys.Core.Enums;
using StudentSurveys.Infrastructure.Import;

namespace StudentSurveys.UnitTests.Infrastructure;

public class CsvUserImportReaderTests
{
    private const string Header = "email,ime,prezime,jmbag,uloga";

    private readonly CsvUserImportReader _reader = new();

    private IReadOnlyList<UserImportRow> ReadRows(string content)
    {
        var result = _reader.Read(content);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    [Fact]
    public void Reads_each_line_into_a_row()
    {
        var rows = ReadRows($"{Header}\nana.anic@algebra.hr,Ana,Anić,0036512345,Student");

        var row = Assert.Single(rows);
        Assert.Equal(new UserImportRow(2, "ana.anic@algebra.hr", "Ana", "Anić", "0036512345", UserRole.Student, "Student"), row);
    }

    [Fact]
    public void Reads_semicolon_files_saved_by_croatian_excel()
    {
        var rows = ReadRows("email;ime;prezime;jmbag;uloga\nana.anic@algebra.hr;Ana;Anić;0036512345;Student");

        Assert.Equal("Anić", Assert.Single(rows).LastName);
    }

    [Theory]
    [InlineData("Student", UserRole.Student)]
    [InlineData("organizator", UserRole.StudentAssociationMember)]
    [InlineData("Član udruge", UserRole.StudentAssociationMember)]
    [InlineData("ADMINISTRATOR", UserRole.Admin)]
    public void Translates_role_names_from_the_file(string roleText, UserRole expected)
    {
        var rows = ReadRows($"{Header}\nana@algebra.hr,Ana,Anić,0036512345,{roleText}");

        Assert.Equal(expected, Assert.Single(rows).Role);
    }

    [Fact]
    public void Unknown_role_keeps_the_original_text()
    {
        var row = Assert.Single(ReadRows($"{Header}\nana@algebra.hr,Ana,Anić,0036512345,Profesor"));

        Assert.Null(row.Role);
        Assert.Equal("Profesor", row.RoleText);
    }

    [Fact]
    public void Quoted_values_may_contain_the_delimiter()
    {
        var row = Assert.Single(ReadRows($"{Header}\nana@algebra.hr,\"Ana, Marija\",Anić,0036512345,Student"));

        Assert.Equal("Ana, Marija", row.FirstName);
    }

    [Fact]
    public void Columns_can_be_in_any_order_and_any_case()
    {
        var row = Assert.Single(ReadRows("Uloga,JMBAG,Prezime,Ime,Email\nStudent,0036512345,Anić,Ana,ana@algebra.hr"));

        Assert.Equal("ana@algebra.hr", row.Email);
        Assert.Equal("Ana", row.FirstName);
        Assert.Equal(UserRole.Student, row.Role);
    }

    [Fact]
    public void Empty_jmbag_becomes_null()
    {
        var row = Assert.Single(ReadRows($"{Header}\nivo@algebra.hr,Ivo,Ivić,,Administrator"));

        Assert.Null(row.Jmbag);
    }

    [Fact]
    public void Line_numbers_match_the_file_even_with_blank_lines()
    {
        var rows = ReadRows($"﻿{Header}\r\nana@algebra.hr,Ana,Anić,0036512345,Student\r\n\r\nivo@algebra.hr,Ivo,Ivić,0036512346,Student\r\n");

        Assert.Equal([2, 4], rows.Select(r => r.LineNumber));
    }

    [Fact]
    public void Missing_columns_are_reported_by_name()
    {
        var result = _reader.Read("email,ime,uloga\nana@algebra.hr,Ana,Student");

        Assert.True(result.IsFailure);
        Assert.Equal("UserImport.MissingColumns", result.Error.Code);
        Assert.Contains("prezime, jmbag", result.Error.Message);
    }

    [Fact]
    public void File_with_only_a_header_has_no_rows()
    {
        Assert.Empty(ReadRows(Header));
    }
}
