using System.Text.Json.Serialization;

namespace Arcwire.Results.AspNetCore;

/// <summary>An <see cref="ErrorDetail"/> as it appears in a response.</summary>
/// <param name="Field">The field it applies to, in camel case. Left out if there isn't one.</param>
/// <param name="Message">What went wrong.</param>
/// <param name="Code">A stable code. Left out if there isn't one.</param>
/// <param name="Title">What the code means. Left out if the code doesn't have one.</param>
public sealed record ErrorResponseItem(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Field,
    string Message,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Code = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Title = null);
