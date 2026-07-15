using System.Reflection;
using HotChocolate.Types;
using HotChocolate.Types.Descriptors;

namespace NAF.Vesta.Proxy.Generated.GraphQL;

/// <summary>
/// Excludes the annotated property from GraphQL input object types while keeping it on output types.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public sealed class GraphQLIgnoreInputAttribute : InputFieldDescriptorAttribute
{
    protected override void OnConfigure(
        IDescriptorContext context,
        IInputFieldDescriptor descriptor,
        MemberInfo? member)
    {
        descriptor.Ignore();
    }
}
