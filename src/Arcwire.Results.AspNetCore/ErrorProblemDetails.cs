using Microsoft.AspNetCore.Mvc;

namespace Arcwire.Results.AspNetCore;

/// <summary>Problem details with a list of everything that went wrong.</summary>
public sealed class ErrorProblemDetails : ProblemDetails
{
    /// <summary>Everything that went wrong. There is always at least one.</summary>
    public required IReadOnlyList<ErrorProblemItem> Errors { get; init; }
}
