using Mundialito.Domain.Common;

namespace Mundialito.UnitTests.Domain;

public class ResultTests
{
    private static readonly Error SampleError = Error.NotFound("Sample.NotFound", "Not here.");

    [Fact]
    public void Success_has_no_error()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public void Failure_exposes_message_and_code()
    {
        var result = Result.Failure(SampleError);

        Assert.True(result.IsFailure);
        Assert.Equal("Not here.", result.ErrorMessage);
        Assert.Equal("Sample.NotFound", result.ErrorCode);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public void Generic_success_carries_value()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Generic_failure_does_not_expose_value()
    {
        Result<int> result = SampleError;

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Success_cannot_carry_an_error_and_failure_requires_one()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
    }
}
