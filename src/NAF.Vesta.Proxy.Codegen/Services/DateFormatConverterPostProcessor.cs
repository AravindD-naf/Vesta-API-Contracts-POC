namespace NAF.Vesta.Proxy.Codegen.Services;

internal static class DateFormatConverterPostProcessor
{
    private const string LenientConverterBody =
        """
            internal class DateFormatConverter : System.Text.Json.Serialization.JsonConverter<System.DateTimeOffset?>
            {
                public override System.DateTimeOffset? Read(ref System.Text.Json.Utf8JsonReader reader, System.Type typeToConvert, System.Text.Json.JsonSerializerOptions options)
                {
                    if (reader.TokenType == System.Text.Json.JsonTokenType.Null)
                    {
                        return null;
                    }

                    var dateTime = reader.GetString();
                    if (dateTime == null)
                    {
                        return null;
                    }

                    if (dateTime.StartsWith("vestaencrypted|", System.StringComparison.Ordinal))
                    {
                        return null;
                    }

                    return System.DateTimeOffset.Parse(dateTime);
                }

                public override void Write(System.Text.Json.Utf8JsonWriter writer, System.DateTimeOffset? value, System.Text.Json.JsonSerializerOptions options)
                {
                    if (value is null)
                    {
                        writer.WriteNullValue();
                        return;
                    }

                    writer.WriteStringValue(value.Value.ToString("yyyy-MM-dd"));
                }
            }
        """;

    public static string Process(string typeName, string sourceCode)
    {
        if (!string.Equals(typeName, "DateFormatConverter", StringComparison.Ordinal))
        {
            return sourceCode;
        }

        const string marker = "internal class DateFormatConverter";
        var start = sourceCode.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            return sourceCode;
        }

        var openBrace = sourceCode.IndexOf('{', start);
        if (openBrace < 0)
        {
            return sourceCode;
        }

        var depth = 0;
        var end = -1;
        for (var i = openBrace; i < sourceCode.Length; i++)
        {
            switch (sourceCode[i])
            {
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    if (depth == 0)
                    {
                        end = i;
                    }

                    break;
            }

            if (end >= 0)
            {
                break;
            }
        }

        if (end < 0)
        {
            return sourceCode;
        }

        return sourceCode[..start] + LenientConverterBody + sourceCode[(end + 1)..];
    }
}
