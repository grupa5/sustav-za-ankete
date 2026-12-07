using StudentSuerverys.Application.Common.Interfaces;

namespace StudentSurveys.UnitTests.TestSupport;

public sealed class FakeCurrentUser(Guid? userId, Guid? sessionId = null) : ICurrentUser
{
    public Guid? UserId { get; } = userId;

    public Guid? SessionId { get; } = sessionId;
}
