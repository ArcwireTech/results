namespace Arcwire.Results;

/// <summary>A stable code for something that can go wrong.</summary>
public interface IErrorCode
{
    /// <summary>What programs match on, such as <c>orders.already_shipped</c>. Don't change it once it is in use.</summary>
    string Value { get; }

    /// <summary>What the code means, for people. It is the same every time, unlike the message.</summary>
    string? Title { get; }
}
