namespace Arcwire.Results;

/// <summary>An expected failure that none of the other errors describe.</summary>
public sealed record Failure(ErrorDetail Detail) : Error(Detail.Message);
