namespace StudentSuerverys.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid? UserId { get; }

    Guid? SessionId { get; }
}
