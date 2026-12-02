namespace Finnanzze.Domain.Common;

/// <summary>The outcome of an operation that can fail in an expected way: a value or an error, never both.</summary>
public sealed class Result<T>
{
    private readonly T? _value;
    private readonly DomainError? _error;

    internal Result(T value) => _value = value;

    internal Result(DomainError error) => _error = error;

    public bool IsSuccess => _error is null;

    public T Value => _error is null
        ? _value!
        : throw new InvalidOperationException($"The result failed with '{_error.Code}' and has no value.");

    public DomainError Error => _error
        ?? throw new InvalidOperationException("The result succeeded and has no error.");
}

public static class Result
{
    public static Result<T> Success<T>(T value) => new(value);

    public static Result<T> Failure<T>(DomainError error) => new(error);
}
