namespace StudentSuerverys.Application.Users.Commands.ChangeUserRole;

public sealed record ChangeUserRoleRequest(string Role)
{
    public ChangeUserRoleCommand ToCommand(Guid userId) => new(userId, Role);
}
