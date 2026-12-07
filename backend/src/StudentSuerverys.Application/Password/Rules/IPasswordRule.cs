using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Password.Rules;

public interface IPasswordRule
{
    Error? Check(PasswordChangeContext context);
}
