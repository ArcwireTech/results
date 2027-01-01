using Microsoft.AspNetCore.Mvc;

namespace Arcwire.Results.AspNetCore;

/// <summary>Problem details with the code of the error, and its details if it has any.</summary>
public sealed class ErrorResponse : ProblemDetails
{
    /// <summary>The code of the error, which is the name of its type unless it was overridden.</summary>
    public string? Code { get; init; }

    /// <summary>The details of an <see cref="Invalid"/> or a <see cref="Conflict"/>. Left out if there aren't any.</summary>
    public IReadOnlyList<ErrorResponseItem> Errors { get; init; } = [];
}
