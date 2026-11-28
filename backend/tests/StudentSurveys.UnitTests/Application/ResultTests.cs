using StudentSuerverys.Application.Common.Results;

namespace StudentSurveys.UnitTests.Application;

public class ResultTests
{
    private static readonly Error SomeError = Error.NotFound("Test.NotFound", "Not found.");

    [Fact]
    public void Success_exposes_value_and_hides_error()
    {
        var result = Result<int>.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Failure_exposes_error_and_hides_value()
    {
        var result = Result<int>.Failure(SomeError);

        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, result.Error);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Error_factories_set_type()
    {
        Assert.Equal(ErrorType.Conflict, Error.Conflict("c", "m").Type);
        Assert.Equal(ErrorType.Forbidden, Error.Forbidden("c", "m").Type);
        Assert.Equal(ErrorType.Unauthorized, Error.Unauthorized("c", "m").Type);
        Assert.Equal(ErrorType.Validation, Error.Validation("c", "m").Type);
        Assert.Equal(ErrorType.Failure, Error.Failure("c", "m").Type);
    }
}
