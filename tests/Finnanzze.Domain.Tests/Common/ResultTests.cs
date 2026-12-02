using AwesomeAssertions;
using Finnanzze.Domain.Common;
using Xunit;

namespace Finnanzze.Domain.Tests.Common;

public class ResultTests
{
    private static readonly DomainError SomeError = new("test.some_error");

    [Fact]
    public void Success_ExposesTheValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(42);
    }

    [Fact]
    public void Failure_ExposesTheError()
    {
        var result = Result.Failure<int>(SomeError);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(SomeError);
    }

    [Fact]
    public void Value_OnFailure_Throws()
    {
        var result = Result.Failure<int>(SomeError);

        var readValue = () => result.Value;

        readValue.Should().Throw<InvalidOperationException>().WithMessage("*test.some_error*");
    }

    [Fact]
    public void Error_OnSuccess_Throws()
    {
        var result = Result.Success(42);

        var readError = () => result.Error;

        readError.Should().Throw<InvalidOperationException>();
    }
}
