using System.Text.Json;
using System.Text.Json.Nodes;
using MTS2000.Core.Models;

namespace MTS2000.Core.Services;

/// <summary>Saves and loads a <see cref="Codeplug"/> as a JSON file on disk.</summary>
public class CodeplugFileService
{
    private const string FormatProperty = "Format";
    private const string FormatName = "MTS2000 codeplug v1";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    public void Save(Codeplug codeplug, string filePath)
    {
        var root = JsonSerializer.SerializeToNode(codeplug, SerializerOptions)!.AsObject();
        root.Insert(0, FormatProperty, FormatName);
        File.WriteAllText(filePath, root.ToJsonString(SerializerOptions));
    }

    /// <summary>Loads and validates a codeplug. Files saved before the format marker existed are still accepted.</summary>
    /// <exception cref="InvalidDataException">The file is JSON but not a usable codeplug.</exception>
    public Codeplug Load(string filePath)
    {
        var json = File.ReadAllText(filePath);
        if (JsonNode.Parse(json) is not JsonObject root)
        {
            throw new InvalidDataException("This file is not an MTS2000 codeplug.");
        }

        if (root.TryGetPropertyValue(FormatProperty, out var format) &&
            !(format is JsonValue value && value.TryGetValue<string>(out var name) && name == FormatName))
        {
            throw new InvalidDataException("This file is not an MTS2000 codeplug, or it uses an unsupported format version.");
        }

        if (root[nameof(Codeplug.Settings)] is not JsonObject || root[nameof(Codeplug.Zones)] is not JsonArray)
        {
            throw new InvalidDataException("This file is not an MTS2000 codeplug: its settings or zones are missing.");
        }

        var codeplug = root.Deserialize<Codeplug>(SerializerOptions)!;
        if (codeplug.Zones.Any(zone => zone?.Channels is null || zone.Channels.Any(channel => channel is null)))
        {
            throw new InvalidDataException("The codeplug file is damaged: it contains an empty zone or channel entry.");
        }

        return codeplug;
    }
}
