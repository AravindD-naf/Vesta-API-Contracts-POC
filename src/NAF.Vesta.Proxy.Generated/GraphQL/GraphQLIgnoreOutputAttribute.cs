using System.Reflection;
using HotChocolate.Types;
using HotChocolate.Types.Descriptors;

namespace NAF.Vesta.Proxy.Generated.GraphQL;

/// <summary>
/// Excludes the annotated property from GraphQL output object types while keeping it on input types.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public sealed class GraphQLIgnoreOutputAttribute : ObjectFieldDescriptorAttribute
{
    protected override void OnConfigure(
        IDescriptorContext context,
        IObjectFieldDescriptor descriptor,
        MemberInfo? member)
    {
        descriptor.Ignore();
    }
}
