namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class AnyOfUnionPostProcessorTests
{
    [Fact]
    public void Process_maps_address_county_from_county2_shell_to_county_enum()
    {
        const string source = """
            namespace Sample;

            public sealed class Address
            {
                [System.Text.Json.Serialization.JsonPropertyName("county")]
                public County2? County { get; set; } = default!;
            }
            """;

        var result = NAF.Vesta.Proxy.Codegen.Services.AnyOfUnionPostProcessor.Process("Address", source);

        Assert.Contains("CountyJsonConverter", result);
        Assert.Contains("public County? County { get; set; }", result);
        Assert.DoesNotContain("County2", result);
    }

    [Fact]
    public void Process_replaces_fully_qualified_county_string_enum_converter()
    {
        const string source = """
            [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<County>))]
            public County? County { get; set; }
            """;

        var result = NAF.Vesta.Proxy.Codegen.Services.CountyJsonConverterPostProcessor.Process(source);

        Assert.Contains("typeof(CountyJsonConverter)", result);
        Assert.DoesNotContain("System.Text.Json.Serialization.CountyJsonConverter", result);
        Assert.DoesNotContain("JsonStringEnumConverter<County>", result);
    }

    [Fact]
    public void Process_replaces_county_string_enum_converter_with_county_json_converter()
    {
        const string source = """
            [JsonConverter(typeof(JsonStringEnumConverter<County>))]
            public County? County { get; set; }
            """;

        var result = NAF.Vesta.Proxy.Codegen.Services.CountyJsonConverterPostProcessor.Process(source);

        Assert.Contains("CountyJsonConverter", result);
        Assert.DoesNotContain("JsonStringEnumConverter<County>", result);
    }
}

public sealed class DateFormatConverterPostProcessorTests
{
    [Fact]
    public void Process_replaces_converter_with_lenient_nullable_version()
    {
        const string source = """
            namespace Sample;

            internal class DateFormatConverter : System.Text.Json.Serialization.JsonConverter<System.DateTimeOffset>
            {
                public override System.DateTimeOffset Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
                {
                    return System.DateTimeOffset.Parse(reader.GetString()!);
                }

                public override void Write(System.Text.Json.Utf8JsonWriter writer, System.DateTimeOffset value, System.Text.Json.JsonSerializerOptions options)
                {
                    writer.WriteStringValue(value.ToString("yyyy-MM-dd"));
                }
            }
            """;

        var result = NAF.Vesta.Proxy.Codegen.Services.DateFormatConverterPostProcessor.Process("DateFormatConverter", source);

        Assert.Contains("JsonConverter<System.DateTimeOffset?>", result);
        Assert.Contains("vestaencrypted|", result);
    }
}
