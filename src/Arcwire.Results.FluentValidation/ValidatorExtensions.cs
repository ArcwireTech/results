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
        Invalid? invalid = null;

        foreach (var failure in validation.Errors.Where(failure => failure.Severity == Severity.Error))
        {
            // A rule on the whole object has an empty property name.
            var field = string.IsNullOrEmpty(failure.PropertyName) ? null : failure.PropertyName;
            var detail = new ErrorDetail(field, failure.ErrorMessage);

            invalid = invalid?.And(detail) ?? new Invalid(detail);

            if (Code(failure) is { } code)
            {
                invalid = invalid.WithErrorCode(code);
            }
        }

        return invalid is null ? input : invalid;
    }

    private static IErrorCode<Invalid>? Code(ValidationFailure failure) =>
        failure.CustomState as IErrorCode<Invalid>
        ?? (string.IsNullOrEmpty(failure.ErrorCode) ? null : new ErrorCode<Invalid>(failure.ErrorCode));
}
