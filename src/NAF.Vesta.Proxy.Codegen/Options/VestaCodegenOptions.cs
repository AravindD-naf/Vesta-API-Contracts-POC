namespace NAF.Vesta.Proxy.Codegen.Options;

public sealed class VestaCodegenOptions
{
    public const string SectionName = "Vesta";

    public string OpenApiUrl { get; set; } = "https://naf.beta.vesta.com/api/v1/swagger";

    public string ApiKey { get; set; } = string.Empty;

    public string ApiVersion { get; set; } = "26.3";

    /// <summary>
    /// Output folder for generated files. Relative paths resolve from the codegen project root.
    /// Defaults to <c>Generated</c> under the codegen project when empty.
    /// </summary>
    public string OutputPath { get; set; } = "../NAF.Vesta.Proxy.Generated";
}
