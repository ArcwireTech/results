namespace Arcwire.Results;

/// <summary>The thing that was asked for doesn't exist.</summary>
public sealed record NotFound(ErrorDetail Detail) : Error(Detail.Message);
