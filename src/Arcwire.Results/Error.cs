namespace Arcwire.Results;

/// <summary>
/// An expected failure. The set is closed, so a switch that handles every error below is exhaustive.
/// </summary>
/// <param name="Message">Written for the caller. The ASP.NET Core package returns it in the response.</param>
public closed record Error(string Message);

/// <summary>The thing that was asked for doesn't exist.</summary>
public sealed record NotFound(string Message) : Error(Message);

/// <summary>The input failed validation.</summary>
public sealed record Invalid(IReadOnlyList<ValidationFailure> Failures)
    : Error("One or more validation errors occurred.")
{
    /// <summary>Creates an error for a single field.</summary>
    public Invalid(string field, string message) : this([new ValidationFailure(field, message)]) { }
}

/// <summary>The request is valid, but the current state doesn't allow it.</summary>
public sealed record Conflict(string Message) : Error(Message);

/// <summary>The caller hasn't been authenticated.</summary>
public sealed record Unauthorized(string Message) : Error(Message);

/// <summary>The caller is known, but isn't allowed to do this.</summary>
public sealed record Forbidden(string Message) : Error(Message);

/// <summary>A dependency isn't available. Trying again later may work.</summary>
public sealed record Unavailable(string Message) : Error(Message);

/// <summary>An expected failure that none of the other errors describe.</summary>
public sealed record Failure(string Message) : Error(Message);

/// <summary>One field that failed validation, and why.</summary>
public sealed record ValidationFailure(string Field, string Message);
