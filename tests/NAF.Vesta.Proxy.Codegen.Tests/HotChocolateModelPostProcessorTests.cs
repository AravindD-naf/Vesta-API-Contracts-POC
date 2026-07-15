using NAF.Vesta.Proxy.Codegen.Options;
using NAF.Vesta.Proxy.Codegen.Services;
using NSwag;

namespace NAF.Vesta.Proxy.Codegen.Tests;

public sealed class HotChocolateModelPostProcessorTests
{
    private static readonly GraphQLFieldPolicy EmptyPolicy = GraphQLFieldPolicy.Empty;

    [Fact]
    public void Process_adds_any_type_for_custom_fields_dictionary()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public string Name { get; set; }
                public Dictionary<string, object> CustomFields { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(1, result.AnyTypeCount);
        Assert.Equal(0, result.IgnoreInputCount);
        Assert.Equal(0, result.IgnoreOutputCount);
        Assert.Contains("GraphQLType(typeof(global::HotChocolate.Types.AnyType))", result.Code);
        Assert.DoesNotContain("GraphQLIgnore", result.Code);
    }

    [Fact]
    public void Process_adds_any_type_for_computed_fields_dictionary()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public string Name { get; set; }
                public System.Collections.Generic.IDictionary<string, object?>? ComputedFields { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(1, result.AnyTypeCount);
        Assert.Contains("GraphQLType(typeof(global::HotChocolate.Types.AnyType))", result.Code);
        Assert.DoesNotContain("GraphQLIgnore", result.Code);
    }

    [Fact]
    public void Process_adds_any_type_for_other_object_valued_string_dictionaries()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public string Name { get; set; }
                public Dictionary<string, object> Metadata { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(1, result.AnyTypeCount);
        Assert.Contains("GraphQLType(typeof(global::HotChocolate.Types.AnyType))", result.Code);
    }

    [Fact]
    public void Process_adds_any_type_for_idictionary_custom_fields()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public string Name { get; set; }
                public System.Collections.Generic.IDictionary<string, object?>? CustomFields { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(1, result.AnyTypeCount);
        Assert.Contains("GraphQLType(typeof(global::HotChocolate.Types.AnyType))", result.Code);
    }

    [Fact]
    public void Process_leaves_bindable_string_dictionary_properties_unmodified()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public string Name { get; set; }
                public System.Collections.Generic.IDictionary<string, string>? ExternalMessageOverrides { get; set; }
                public System.Collections.Generic.IDictionary<string, bool?>? Facts { get; set; }
                public System.Collections.Generic.IDictionary<string, ValidationStatus>? Validations { get; set; }
                public System.Collections.Generic.IDictionary<string, System.Guid>? RefMappings { get; set; }
                public System.Collections.Generic.IDictionary<string, System.Collections.Generic.ICollection<string>>? ProviderErrorMessages { get; set; }
                public System.Collections.Generic.IDictionary<string, System.Collections.Generic.ICollection<DUDOCreditOverrideCode>>? DudoCreditOverrides { get; set; }
                public System.Collections.Generic.IDictionary<string, DynamicSchemaElement>? Properties { get; set; }
            }

            public enum ValidationStatus
            {
                Valid
            }

            public enum DUDOCreditOverrideCode
            {
                Code
            }

            public sealed class DynamicSchemaElement
            {
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(0, result.AnyTypeCount);
        Assert.Equal(source, result.Code);
        Assert.DoesNotContain("GraphQLIgnore", result.Code);
        Assert.DoesNotContain("GraphQLType", result.Code);
    }

    [Fact]
    public void Process_leaves_enum_keyed_dictionary_properties_unmodified()
    {
        const string source = """
            namespace Sample;

            public enum ConflictSharedInterest
            {
                SharedHoldingCompany
            }

            public sealed class Loan
            {
                public System.Collections.Generic.IDictionary<ConflictSharedInterest, System.Collections.Generic.ICollection<System.Guid>>? ConflictSharedInterests { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(0, result.AnyTypeCount);
        Assert.Equal(source, result.Code);
        Assert.DoesNotContain("GraphQLIgnore", result.Code);
    }

    [Fact]
    public void Process_adds_graphql_ignore_for_json_element_properties()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public System.Text.Json.JsonElement Payload { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(1, result.IgnoreCount);
        Assert.Equal(0, result.AnyTypeCount);
        Assert.Contains("[global::HotChocolate.GraphQLIgnore]", result.Code);
    }

    [Fact]
    public void Process_adds_graphql_ignore_for_non_dictionary_object_properties()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                public object Payload { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Loan", source, EmptyPolicy);

        Assert.Equal(1, result.IgnoreCount);
        Assert.Equal(0, result.AnyTypeCount);
        Assert.Contains("[global::HotChocolate.GraphQLIgnore]", result.Code);
    }

    [Fact]
    public void Process_leaves_bindable_properties_unmodified()
    {
        const string source = """
            namespace Sample;

            public sealed class Borrower
            {
                public string FirstName { get; set; }
            }
            """;

        var result = HotChocolateModelPostProcessor.Process("Borrower", source, EmptyPolicy);

        Assert.Equal(0, result.IgnoreCount);
        Assert.Equal(0, result.AnyTypeCount);
        Assert.Equal(source, result.Code);
    }

    [Fact]
    public void Process_adds_graphql_ignore_input_for_read_only_property()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                [System.Text.Json.Serialization.JsonPropertyName("closingDate")]
                public System.DateTimeOffset? ClosingDate { get; set; }

                [System.Text.Json.Serialization.JsonPropertyName("closingDateEstimate")]
                public System.DateTimeOffset? ClosingDateEstimate { get; set; }
            }
            """;

        var policy = CreatePolicy(new GraphQLCodegenOptions());
        var result = HotChocolateModelPostProcessor.Process("Loan", source, policy);

        Assert.Equal(1, result.IgnoreInputCount);
        Assert.Equal(0, result.IgnoreOutputCount);
        Assert.Contains("GraphQLIgnoreInput", result.Code);
        Assert.DoesNotContain("GraphQLIgnoreOutput", result.Code);
        Assert.Contains("closingDate", result.Code);
        Assert.DoesNotContain("GraphQLIgnoreInput]\n        [System.Text.Json.Serialization.JsonPropertyName(\"closingDateEstimate\")", result.Code);
    }

    [Fact]
    public void Process_adds_graphql_ignore_output_for_write_only_action()
    {
        const string source = """
            namespace Sample;

            public sealed class CollectionItem
            {
                [System.Text.Json.Serialization.JsonPropertyName("$action")]
                public string? Action { get; set; }

                [System.Text.Json.Serialization.JsonPropertyName("id")]
                public System.Guid? Id { get; set; }
            }
            """;

        var policy = CreatePolicy(new GraphQLCodegenOptions());
        var result = HotChocolateModelPostProcessor.Process("CollectionItem", source, policy);

        Assert.Equal(0, result.IgnoreInputCount);
        Assert.Equal(1, result.IgnoreOutputCount);
        Assert.Contains("GraphQLIgnoreOutput", result.Code);
        Assert.DoesNotContain("[global::HotChocolate.GraphQLIgnore]", result.Code);
    }

    [Fact]
    public void Process_force_include_keeps_read_only_property_on_input()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                [System.Text.Json.Serialization.JsonPropertyName("customFields")]
                public System.Collections.Generic.IDictionary<string, object?>? CustomFields { get; set; }
            }
            """;

        var policy = CreatePolicy(new GraphQLCodegenOptions
        {
            InputReadOnly = new GraphQLFieldOverrideList
            {
                ForceInclude = ["Loan.customFields"]
            }
        });

        var result = HotChocolateModelPostProcessor.Process("Loan", source, policy);

        Assert.Equal(0, result.IgnoreInputCount);
        Assert.Contains("GraphQLType(typeof(global::HotChocolate.Types.AnyType))", result.Code);
        Assert.DoesNotContain("GraphQLIgnoreInput", result.Code);
    }

    [Fact]
    public void Process_adds_ignore_input_for_read_only_computed_fields_dictionary()
    {
        const string source = """
            namespace Sample;

            public sealed class Loan
            {
                [System.Text.Json.Serialization.JsonPropertyName("computedFields")]
                public System.Collections.Generic.IDictionary<string, object?>? ComputedFields { get; set; }
            }
            """;

        var policy = CreatePolicy(new GraphQLCodegenOptions());
        var result = HotChocolateModelPostProcessor.Process("Loan", source, policy);

        Assert.Equal(1, result.AnyTypeCount);
        Assert.Equal(1, result.IgnoreInputCount);
        Assert.Contains("GraphQLType(typeof(global::HotChocolate.Types.AnyType))", result.Code);
        Assert.Contains("GraphQLIgnoreInput", result.Code);
    }

    [Fact]
    public void Process_marks_all_properties_ignore_input_when_schema_is_read_only()
    {
        const string source = """
            namespace Sample;

            public partial class LenderCreditRequest
            {
                [System.Text.Json.Serialization.JsonPropertyName("id")]
                public System.Guid? Id { get; set; }

                [System.Text.Json.Serialization.JsonPropertyName("amount")]
                public decimal? Amount { get; set; }
            }
            """;

        var policy = CreatePolicy(new GraphQLCodegenOptions());
        var result = HotChocolateModelPostProcessor.Process("LenderCreditRequest", source, policy);

        Assert.Equal(2, result.IgnoreInputCount);
        Assert.Contains("GraphQLIgnoreInput", result.Code);
        Assert.Contains("SchemaPlaceholder", result.Code);
        Assert.Contains("GraphQLIgnoreOutput", result.Code);
    }

    private static GraphQLFieldPolicy CreatePolicy(GraphQLCodegenOptions options)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "openapi-readonly.json");
        var document = OpenApiDocument.FromFileAsync(path).GetAwaiter().GetResult();
        var index = OpenApiGraphQLFieldIndex.Build(document);
        var knownSchemaNames = new HashSet<string>(document.Components.Schemas.Keys, StringComparer.Ordinal);
        return GraphQLFieldPolicy.Create(index, options, knownSchemaNames);
    }
}
