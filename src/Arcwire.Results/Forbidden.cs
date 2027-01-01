namespace Arcwire.Results;

/// <summary>The caller isn't allowed to do this.</summary>
public sealed record Forbidden(ErrorDetail Detail) : Error(Detail.Message);
