using NAF.Vesta.Proxy.Codegen.Commands.Clean;
using NAF.Vesta.Proxy.Codegen.Commands.Generate;
using Spectre.Console.Cli;

namespace NAF.Vesta.Proxy.Codegen;

internal static class CodegenCommandApp
{
    public static CommandApp Create()
    {
        var app = new CommandApp();
        app.Configure(config =>
        {
            config.SetApplicationName("vesta-codegen");
            config.AddCommand<GenerateCommand>("generate")
                .WithDescription("Fetch Vesta OpenAPI and generate models plus HttpClient.");
            config.AddCommand<CleanCommand>("clean")
                .WithDescription("Remove generated models and client from the output folder.");
        });

        return app;
    }
}
