using System.Runtime.Serialization;

namespace AmharicKeyboard.Core.Models;

/// <summary>
/// Root schema for phonetic_mappings.json.
/// </summary>
[DataContract]
public sealed class MappingConfig
{
    [DataMember(Name = "version")]
    public string Version { get; set; } = string.Empty;

    [DataMember(Name = "source")]
    public string Source { get; set; } = string.Empty;

    [DataMember(Name = "orderNames")]
    public List<string> OrderNames { get; set; } = [];

    [DataMember(Name = "amharic")]
    public AmharicSection Amharic { get; set; } = new();

    [DataMember(Name = "unicodeExtensions")]
    public UnicodeExtensionsSection UnicodeExtensions { get; set; } = new();

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        Version ??= string.Empty;
        Source ??= string.Empty;
        OrderNames ??= [];
        Amharic ??= new AmharicSection();
        UnicodeExtensions ??= new UnicodeExtensionsSection();
    }
}

[DataContract]
public sealed class AmharicSection
{
    [DataMember(Name = "families")]
    public List<CharacterFamily> Families { get; set; } = [];

    [DataMember(Name = "punctuation")]
    public List<MappingEntry> Punctuation { get; set; } = [];

    [DataMember(Name = "numbers")]
    public List<MappingEntry> Numbers { get; set; } = [];

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        Families ??= [];
        Punctuation ??= [];
        Numbers ??= [];
    }
}

[DataContract]
public sealed class UnicodeExtensionsSection
{
    [DataMember(Name = "groups")]
    public List<CharacterGroup> Groups { get; set; } = [];

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        Groups ??= [];
    }
}

[DataContract]
public sealed class CharacterFamily
{
    [DataMember(Name = "name")]
    public string Name { get; set; } = string.Empty;

    [DataMember(Name = "entries")]
    public List<MappingEntry> Entries { get; set; } = [];

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        Name ??= string.Empty;
        Entries ??= [];
    }
}

[DataContract]
public sealed class CharacterGroup
{
    [DataMember(Name = "name")]
    public string Name { get; set; } = string.Empty;

    [DataMember(Name = "entries")]
    public List<MappingEntry> Entries { get; set; } = [];

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        Name ??= string.Empty;
        Entries ??= [];
    }
}

[DataContract]
public sealed class MappingEntry
{
    [DataMember(Name = "order")]
    public int? Order { get; set; }

    [DataMember(Name = "keys")]
    public List<string> Keys { get; set; } = [];

    [DataMember(Name = "char")]
    public string Char { get; set; } = string.Empty;

    [DataMember(Name = "description")]
    public string? Description { get; set; }

    /// <summary>Display string joining all key variants with " / ".</summary>
    [IgnoreDataMember]
    public string KeysDisplay => string.Join(" / ", Keys);

    [OnDeserialized]
    private void OnDeserialized(StreamingContext context)
    {
        Keys ??= [];
        Char ??= string.Empty;
    }
}
