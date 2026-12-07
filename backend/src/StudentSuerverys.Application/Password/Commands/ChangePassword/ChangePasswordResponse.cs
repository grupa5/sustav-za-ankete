namespace StudentSuerverys.Application.Password.Commands.ChangePassword;

public sealed record ChangePasswordResponse(DateTime ChangedAt, int RevokedSessions);
