namespace Arcwire.Results;

/// <summary>A code that fits one error, so the compiler rejects it on any other.</summary>
/// <typeparam name="TError">The error it fits, or <see cref="Error"/> for a code that fits any of them.</typeparam>
/// <param name="Value">What programs match on, such as <c>orders.already_shipped</c>. Don't change it once it is in use.</param>
/// <param name="Title">What the code means, for people. It is the same every time, unlike the message.</param>
public record ErrorCode<TError>(string Value, string? Title = null) : IErrorCode<TError> where TError : Error;
