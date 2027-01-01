using Microsoft.Extensions.Logging;

namespace Arcwire.Results;

/// <summary>
/// An expected failure. Only this library can inherit from it directly, so a switch that handles its seven
/// errors is exhaustive. To be more specific, inherit from one of those seven.
/// </summary>
/// <param name="Message">What went wrong, written for the caller.</param>
public closed record Error(string Message)
{
    /// <summary>
    /// Identifies the error in logs and responses. It is the name of the type, so override it if the code has
    /// to stay the same when the type is renamed.
    /// </summary>
    public virtual string Code => GetType().Name;

    /// <summary>
    /// A number that finds this error in the logs. It is never sent to the caller. Your own errors need one
    /// each, from 1000 up, because the library uses the numbers below that.
    /// </summary>
    public abstract int EventId { get; }

    /// <summary>How serious the error is when it is logged. It is never sent to the caller.</summary>
    public virtual LogLevel Severity => LogLevel.Information;
}
