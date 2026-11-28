using StudentSuerverys.Application.Common.Interfaces;

namespace StudentSurveys.UnitTests.TestSupport;

public sealed class FakeCurrentUser(Guid? userId) : ICurrentUser
{
    public Guid? UserId { get; } = userId;
}
