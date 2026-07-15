using System.Text.Json;
using NAF.Vesta.Proxy.Generated.Models;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class CountyJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new CountyJsonConverter() }
    };

    [Theory]
    [InlineData("\"BelknapCounty\"", County.BelknapCounty)]
    [InlineData("\"Belknap County\"", County.BelknapCounty)]
    [InlineData("\"DillinghamCensusArea\"", County.DillinghamCensusArea)]
    [InlineData("\"Dillingham Census Area\"", County.DillinghamCensusArea)]
    public void Read_accepts_enum_name_and_enum_member_value(string json, County expected)
    {
        var county = JsonSerializer.Deserialize<County?>(json, Options);
        Assert.Equal(expected, county);
    }

    [Fact]
    public void Read_returns_null_for_unknown_county()
    {
        var county = JsonSerializer.Deserialize<County?>("\"Not A Real County\"", Options);
        Assert.Null(county);
    }
}
