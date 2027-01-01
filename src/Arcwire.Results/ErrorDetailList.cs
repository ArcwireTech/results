using System.Collections;

namespace Arcwire.Results;

/// <summary>A list that compares and prints by content, which the error records then do too.</summary>
internal sealed class ErrorDetailList : IReadOnlyList<ErrorDetail>, IEquatable<ErrorDetailList>
{
    public static readonly ErrorDetailList Empty = new([]);

    private readonly ErrorDetail[] _details;

    private ErrorDetailList(ErrorDetail[] details) => _details = details;

    public int Count => _details.Length;

    public ErrorDetail this[int index] => _details[index];

    public static ErrorDetailList Append(IReadOnlyList<ErrorDetail> details, ErrorDetail detail) => new([.. details, detail]);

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
