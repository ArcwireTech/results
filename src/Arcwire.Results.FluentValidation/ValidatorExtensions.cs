using FluentValidation;
using FluentValidation.Results;

namespace Arcwire.Results.FluentValidation;

/// <summary>Runs a validator and returns a result.</summary>
public static class ValidatorExtensions
{
    /// <summary>Returns the input, or an <see cref="Invalid"/> with every failure.</summary>
    /// <remarks>Only failures with a severity of <see cref="Severity.Error"/> count.</remarks>
    /// <param name="validator">The validator to run.</param>
    /// <param name="input">What to validate.</param>
    /// <param name="error">The error to add the failures to, if it should be one of your own.</param>
    public static Result<T> Check<T>(this IValidator<T> validator, T input, Invalid? error = null) where T : notnull =>
        ToResult(input, validator.Validate(input), error);

    /// <inheritdoc cref="Check{T}"/>
    public static Task<Result<T>> CheckAsync<T>(
        this IValidator<T> validator, T input, CancellationToken cancellationToken = default) where T : notnull =>
        validator.CheckAsync(input, null, cancellationToken);

    /// <inheritdoc cref="Check{T}"/>
    public static async Task<Result<T>> CheckAsync<T>(
        this IValidator<T> validator, T input, Invalid? error, CancellationToken cancellationToken = default) where T : notnull =>
        ToResult(input, await validator.ValidateAsync(input, cancellationToken).ConfigureAwait(false), error);

    private static Result<T> ToResult<T>(T input, ValidationResult validation, Invalid? error) where T : notnull
    {
        var failures = validation.Errors.Where(failure => failure.Severity == Severity.Error).ToArray();

        if (failures.Length == 0)
        {
            return input;
        }

        // A rule on the whole object has an empty property name.
        return failures.Aggregate(error ?? new Invalid(), (invalid, failure) => invalid.WithDetail(
            string.IsNullOrEmpty(failure.PropertyName) ? null : failure.PropertyName, failure.ErrorMessage, failure.ErrorCode));
    }
}
