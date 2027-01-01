using System.Collections.ObjectModel;

namespace Arcwire.Results;

/// <summary>A list that compares and prints by content, so that the errors do too. Records don't do that for a normal list.</summary>
internal sealed class ErrorDetailList(params ErrorDetail[] details) : ReadOnlyCollection<ErrorDetail>(details)
{
    public override bool Equals(object? obj) => obj is ErrorDetailList other && this.SequenceEqual(other);

    public override int GetHashCode() => this.Aggregate(0, HashCode.Combine);

    public override string ToString() => $"[{string.Join(", ", this)}]";
}
