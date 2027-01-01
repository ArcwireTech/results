using FluentValidation;
using FluentValidation.Results;

namespace Arcwire.Results.FluentValidation;

/// <summary>Runs a validator and returns a result.</summary>
public static class ValidatorExtensions
{
    /// <summary>Returns the input, or an <see cref="Invalid"/> with every failure.</summary>
    /// <remarks>Only failures with a severity of <see cref="Severity.Error"/> count.</remarks>
    public static Result<T> Check<T>(this IValidator<T> validator, T input) where T : notnull =>
        ToResult(input, validator.Validate(input));

    /// <inheritdoc cref="Check{T}"/>
    public static async Task<Result<T>> CheckAsync<T>(
        this IValidator<T> validator, T input, CancellationToken cancellationToken = default) where T : notnull =>
        ToResult(input, await validator.ValidateAsync(input, cancellationToken).ConfigureAwait(false));

    private static Result<T> ToResult<T>(T input, ValidationResult validation) where T : notnull
    {
        ErrorDetail[] details =
        [
            .. validation.Errors
                .Where(failure => failure.Severity == Severity.Error)
                .Select(ToDetail),
        ];

        return details.Length == 0 ? input : new Invalid(details);
    }

    // A rule on the whole object has an empty property name.
    private static ErrorDetail ToDetail(ValidationFailure failure) => new(
        string.IsNullOrEmpty(failure.PropertyName) ? null : failure.PropertyName,
        failure.ErrorMessage,
        failure.CustomState as ErrorCode ?? (string.IsNullOrEmpty(failure.ErrorCode) ? null : new ErrorCode(failure.ErrorCode)));
}
