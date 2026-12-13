using StudentSuerverys.Application.Users.Commands.ImportUsers;
using StudentSurveys.Core.Constants;

namespace StudentSurveys.UnitTests.Application.Users;

public class ImportUsersCommandValidatorTests
{
    private readonly ImportUsersCommandValidator _validator = new();

    [Fact]
    public void File_with_content_passes()
    {
        Assert.True(_validator.Validate(new ImportUsersCommand("email,ime,prezime,jmbag,uloga")).IsValid);
    }

    [Fact]
    public void Empty_file_fails()
    {
        Assert.False(_validator.Validate(new ImportUsersCommand("")).IsValid);
    }

    [Fact]
    public void Too_large_file_fails()
    {
        var content = new string('a', UserImportRules.MaxContentLength + 1);

        Assert.False(_validator.Validate(new ImportUsersCommand(content)).IsValid);
    }
}
