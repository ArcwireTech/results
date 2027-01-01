using System.Runtime.CompilerServices;
using Xunit;
using Xunit.Sdk;

namespace Arcwire.Results.Xunit;

/// <summary>Adds assertions for results to <see cref="Assert"/>.</summary>
public static class AssertExtensions
{
    extension(Assert)
    {
        /// <summary>Checks that the result holds a value, and returns it.</summary>
        public static T Success<T>(Result<T> result) where T : notnull => result switch
        {
            Error error => throw Failure("a success", error),
            T value => value,
            null => throw Failure("a success", null),
        };

        /// <summary>Checks that the result is a success.</summary>
        public static void Success(Result result)
        {
            if (result is not Arcwire.Results.Success)
            {
                throw Failure("a success", ((IUnion)result).Value);
            }
        }

        /// <summary>Checks that the result holds this error, or one that inherits from it, and returns it.</summary>
        public static TError Error<TError>(IUnion result) where TError : Error =>
            result.Value as TError ?? throw Failure(typeof(TError).Name, result.Value);
    }

    private static XunitException Failure(string expected, object? actual) =>
        new($"Expected: {expected}{Environment.NewLine}Actual:   {actual ?? "an empty result"}");
}
