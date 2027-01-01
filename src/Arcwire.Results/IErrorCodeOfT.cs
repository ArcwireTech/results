namespace Arcwire.Results;

/// <summary>
/// A code that can be given to a <typeparamref name="TError"/>. Most codes are an <see cref="ErrorCode{TError}"/>.
/// For a code that fits several errors, write a record that implements this once for each of them.
/// </summary>
/// <typeparam name="TError">The error it fits, or <see cref="Error"/> for a code that fits any of them.</typeparam>
public interface IErrorCode<in TError> : IErrorCode where TError : Error;
