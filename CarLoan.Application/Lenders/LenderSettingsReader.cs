using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace CarLoan.Application.Lenders;

internal static class LenderSettingsReader
{
    public static TSettings Read<TSettings>(Stream json, string sourceName) =>
        JsonSerializer.Deserialize<TSettings>(json, CreateOptions())
            ?? throw new InvalidOperationException($"Lender settings '{sourceName}' are empty.");

    // Not cached: cached options check each type once per process, so what a test saw hung on
    // which tests ran before it.
    private static JsonSerializerOptions CreateOptions() => new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RequireEverySetting } }
    };

    // A setting is a property the constructor or a setter fills; a missing key for one would
    // otherwise leave it at 0 or null without a word, so each is required. A computed property
    // is not a setting: it is dropped, so a key naming it is unknown and refused.
    private static void RequireEverySetting(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
            return;

        // The constructor that fills the type decides which keys are settings; with more than one
        // public constructor that would be a guess.
        var constructors = typeInfo.Type.GetConstructors();
        if (constructors.Length > 1)
            throw new InvalidOperationException(
                $"Settings type '{typeInfo.Type.Name}' must have at most one public constructor.");

        var constructorParameters = constructors
            .SelectMany(constructor => constructor.GetParameters())
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var index = typeInfo.Properties.Count - 1; index >= 0; index--)
        {
            var property = typeInfo.Properties[index];

            if (property.Set is null && !constructorParameters.Contains(property.Name))
            {
                typeInfo.Properties.RemoveAt(index);
                // Stryker disable once Statement: equivalent, because the skipped Set and IsRequired writes hit a JsonPropertyInfo already removed from typeInfo.Properties, which System.Text.Json never configures or reads, and the type info is still mutable, so neither write throws.
                continue;
            }

            // .NET 8 refuses to mark a get-only property required. The constructor sets the
            // value; the no-op setter only satisfies that check.
            property.Set ??= (_, _) => { };
            property.IsRequired = true;
        }
    }
}
