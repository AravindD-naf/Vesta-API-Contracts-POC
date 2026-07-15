using HotChocolate.Types.Descriptors;

namespace NAF.Vesta.Proxy.API.GraphQL;

/// <summary>
/// Preserves C# / OpenAPI x-enumNames casing in GraphQL enum values (e.g. BelknapCounty, not BELKNAP_COUNTY).
/// </summary>
public sealed class VestaEnumNamingConventions : DefaultNamingConventions
{
    public override string GetEnumValueName(object value)
        => value.ToString() ?? string.Empty;
}
