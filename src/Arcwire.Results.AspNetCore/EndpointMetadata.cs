using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Metadata;

namespace Arcwire.Results.AspNetCore;

/// <summary>Lets a response describe itself to OpenAPI with the metadata of another one.</summary>
internal static class EndpointMetadata
{
    // The method is an explicit interface implementation, so it can only be called through a type parameter.
    public static void Populate<TResponse>(MethodInfo method, EndpointBuilder builder)
        where TResponse : IEndpointMetadataProvider =>
        TResponse.PopulateMetadata(method, builder);
}
