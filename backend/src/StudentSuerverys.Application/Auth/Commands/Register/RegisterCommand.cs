using Mediator;
using StudentSuerverys.Application.Common.Results;

namespace StudentSuerverys.Application.Auth.Commands.Register;

public sealed record RegisterCommand(
    string Email,
    string Username,
    string Password,
    string FirstName,
    string LastName,
    string Jmbag) : ICommand<Result<RegisterResponse>>;
