using FluentValidation;

namespace Arcwire.Results.FluentValidation;

/// <summary>Lets a rule use a code from a catalogue.</summary>
public static class RuleBuilderExtensions
{
    /// <summary>Sets the code for a failure of the previous rule. This uses the rule's custom state.</summary>
    public static IRuleBuilderOptions<T, TProperty> WithErrorCode<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule, ErrorCode code) =>
        rule.WithErrorCode(code.Value).WithState(_ => code);
}
