using System.Text.Json;
using NAF.Vesta.Proxy.API.Http;
using NAF.Vesta.Proxy.Generated.Clients;

namespace NAF.Vesta.Proxy.API.Tests;

public sealed class JsonDeserializationFailureLoggerTests
{
    [Fact]
    public void TryReadJsonValueAtPath_returns_scalar_at_path()
    {
        const string json = """{"subjectProperty":{"address":{"county":"Belknap County"}}}""";

        var value = JsonDeserializationFailureLogger.TryReadJsonValueAtPath(
            json,
            "$.subjectProperty.address.county");

        Assert.Equal("Belknap County", value);
    }

    [Fact]
    public void FindJsonException_returns_nested_json_exception()
    {
        var jsonException = new JsonException("bad", "$.county", 0, 0);
        var apiException = new ApiException("deserialize failed", 200, "{}", new Dictionary<string, IEnumerable<string>>(), jsonException);

        var found = JsonDeserializationFailureLogger.FindJsonException(apiException);

        Assert.Same(jsonException, found);
        Assert.Equal("$.county", found?.Path);
    }
}
