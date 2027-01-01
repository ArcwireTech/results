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
}
