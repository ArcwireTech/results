using FluentValidation;

namespace Arcwire.Results.FluentValidation;

/// <summary>Lets a rule use a code from a catalogue.</summary>
public static class RuleBuilderExtensions
{
    /// <summary>Sets the code for a failure of the previous rule. It has to fit an <see cref="Invalid"/>. This uses the rule's custom state.</summary>
    public static IRuleBuilderOptions<T, TProperty> WithErrorCode<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, IErrorCode<Invalid> code) =>
        rule.WithErrorCode(code.Value).WithState(_ => code);
}
