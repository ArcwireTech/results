using Microsoft.AspNetCore.Mvc;

namespace Arcwire.Results.AspNetCore;

/// <summary>Problem details with a code, or with a list of everything that went wrong.</summary>
public sealed class ErrorResponse : ProblemDetails
{
    /// <summary>The code of an error that doesn't have details. Left out if there isn't one.</summary>
    public string? Code { get; init; }

    /// <summary>The details of an <see cref="Invalid"/> or a <see cref="Conflict"/>. Left out if there aren't any.</summary>
    public IReadOnlyList<ErrorResponseItem> Errors { get; init; } = [];
}
