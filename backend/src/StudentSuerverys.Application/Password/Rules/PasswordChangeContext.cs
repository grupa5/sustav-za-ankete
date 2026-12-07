namespace StudentSuerverys.Application.Password.Rules;

public sealed record PasswordChangeContext(string CurrentPassword, string NewPassword, string Username);
