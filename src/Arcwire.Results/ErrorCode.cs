namespace Arcwire.Results;

/// <summary>
/// A stable code for something that can go wrong. Inherit from it to build a catalogue of your own codes.
/// </summary>
/// <remarks>
/// Codes are records, so a code only equals another of the same type with the same content. Compare with the
/// entry in the catalogue, or compare <paramref name="Value"/>.
/// </remarks>
/// <param name="Value">What programs match on, such as <c>orders.already_shipped</c>. Don't change it once it is in use.</param>
/// <param name="Title">What the code means, for people. It is the same every time, unlike the message.</param>
public record ErrorCode(string Value, string? Title = null);
