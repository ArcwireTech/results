using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arcwire.Results.AspNetCore;

internal static partial class FieldName
{
    /// <summary>Matches a field name to the JSON, so <c>Lines[0].Sku</c> becomes <c>lines[0].sku</c>.</summary>
    public static string? ToJson(string? field) => field is null
        ? null
        : PropertyName().Replace(field, name => JsonNamingPolicy.CamelCase.ConvertName(name.Value));

    // Each part of the path, without its index.
    [GeneratedRegex(@"(?<=^|\.)[^.\[]+")]
    private static partial Regex PropertyName();
}
