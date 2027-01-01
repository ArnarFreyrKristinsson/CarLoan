using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace CarLoan.Application.Lenders;

internal static class LenderSettingsReader
{
    /// <summary>
    /// Reads a lender's settings file and refuses one with a missing or misspelled setting, so a buyer is
    /// never quoted a price from incomplete terms.
    /// </summary>
    public static TSettings Read<TSettings>(Stream json, string sourceName) =>
        JsonSerializer.Deserialize<TSettings>(json, CreateOptions())
            ?? throw new InvalidOperationException($"Lender settings '{sourceName}' are empty.");

    /// <summary>
    /// Sets how strict the reading is, so an unknown or missing setting is an error and not silently
    /// ignored.
    /// </summary>
    // Not cached: a cached options instance makes test results depend on test order.
    private static JsonSerializerOptions CreateOptions() => new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RequireEverySetting } }
    };

    /// <summary>
    /// Makes leaving out a setting an error, since a forgotten fee or discount would otherwise quietly
    /// count as zero.
    /// </summary>
    private static void RequireEverySetting(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object)
            return;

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

            // The no-op setter only lets .NET 8 mark this get-only property required.
            property.Set ??= (_, _) => { };
            property.IsRequired = true;
        }
    }
}
