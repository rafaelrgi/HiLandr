namespace HiLandr.Core;

/// <summary>
/// Represents an operation result that either carries a value or an error message.
/// </summary>
/// <typeparam name="T">Reference type of the value produced on success.</typeparam>
public readonly record struct Result<T> where T : class
{
    private Result(T? value, bool success, string? errorMessage)
    {
        (Value, Success, ErrorMessage) = (value, success, errorMessage);
    }

    /// <summary>
    /// The value produced by a successful operation; otherwise <see langword="null"/>.
    /// </summary>
    public T? Value { get; }

    /// <summary>
    /// Whether the operation succeeded.
    /// </summary>
    public bool Success { get; }

    /// <summary>
    /// The error description when <see cref="Success"/> is <see langword="false"/>; otherwise <see langword="null"/>.
    /// </summary>
    public string? ErrorMessage { get; }

    /// <summary>
    /// Creates a successful result carrying <paramref name="value"/>.
    /// </summary>
    /// <param name="value">The value produced by the operation.</param>
    /// <returns>A result with <see cref="Success"/> set to <see langword="true"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is <see langword="null"/>.</exception>
    public static Result<T> Ok(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, true, null);
    }

    /// <summary>
    /// Creates a failed result carrying an error message.
    /// </summary>
    /// <param name="errorMessage">The description of the failure.</param>
    /// <returns>A result with <see cref="Success"/> set to <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="errorMessage"/> is empty or whitespace.</exception>
    public static Result<T> Fail(string errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
        return new Result<T>(null, false, errorMessage);
    }
}
