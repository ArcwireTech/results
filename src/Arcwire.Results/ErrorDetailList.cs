using System.Collections;

namespace Arcwire.Results;

/// <summary>
/// A copy of the details, so they can't change after the error is created. It compares and prints by
/// content, which the error records then do too.
/// </summary>
internal sealed class ErrorDetailList : IReadOnlyList<ErrorDetail>, IEquatable<ErrorDetailList>
{
    private readonly ErrorDetail[] _details;

    public ErrorDetailList(IReadOnlyList<ErrorDetail> details)
    {
        ArgumentNullException.ThrowIfNull(details);

        _details = [.. details];

        if (_details.Length == 0)
        {
            throw new ArgumentException("An error needs at least one detail.", nameof(details));
        }
    }

    public int Count => _details.Length;

    public ErrorDetail this[int index] => _details[index];

    public IEnumerator<ErrorDetail> GetEnumerator() => _details.AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(ErrorDetailList? other) => other is not null && _details.SequenceEqual(other._details);

    public override bool Equals(object? obj) => Equals(obj as ErrorDetailList);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var detail in _details)
        {
            hash.Add(detail);
        }

        return hash.ToHashCode();
    }

    public override string ToString() => $"[{string.Join(", ", _details.AsEnumerable())}]";
}
