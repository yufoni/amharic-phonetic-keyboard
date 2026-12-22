using System.Reflection;
using System.Runtime.Serialization.Json;
using AmharicKeyboard.Core.Models;

namespace AmharicKeyboard.Core.Engine;

/// <summary>
/// Loads and validates the embedded phonetic_mappings.json configuration.
/// </summary>
public static class MappingLoader
{
    private const string ResourceName = "AmharicKeyboard.Core.Resources.phonetic_mappings.json";

    public static MappingConfig LoadEmbedded()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");

        return LoadFromStream(stream);
    }

    public static MappingConfig LoadFromStream(Stream stream)
    {
        var serializer = new DataContractJsonSerializer(typeof(MappingConfig));
        var config = serializer.ReadObject(stream) as MappingConfig;
        return config ?? throw new InvalidOperationException("Failed to deserialize phonetic_mappings.json.");
    }

    /// <summary>
    /// Enumerates all key-to-character pairs active for the specified keyboard mode.
    /// </summary>
    public static IEnumerable<(string Sequence, string Output)> EnumerateMappings(MappingConfig config, KeyboardMode mode)
    {
        if (mode == KeyboardMode.English)
            yield break;

        foreach (var family in config.Amharic.Families)
        {
            foreach (var entry in family.Entries)
            {
                foreach (var key in entry.Keys)
                    yield return (key, entry.Char);
            }
        }

        foreach (var entry in config.Amharic.Punctuation)
        {
            foreach (var key in entry.Keys)
                yield return (key, entry.Char);
        }

        foreach (var entry in config.Amharic.Numbers)
        {
            foreach (var key in entry.Keys)
                yield return (key, entry.Char);
        }

        if (mode != KeyboardMode.Unicode)
            yield break;

        foreach (var group in config.UnicodeExtensions.Groups)
        {
            foreach (var entry in group.Entries)
            {
                foreach (var key in entry.Keys)
                    yield return (key, entry.Char);
            }
        }
    }
}
