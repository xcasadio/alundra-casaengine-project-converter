#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Alundra.Rendering.Effects;

/// <summary>Authoring data for one local or global bank; not loaded by the game.</summary>
public sealed class EffectAsset
{
    public const int CurrentVersion = 1;
    public int Version { get; set; } = CurrentVersion;
    public Guid Id { get; set; }
    public string Source { get; set; } = "";
    public int? MapIndex { get; set; }
    public string? SheetTextureAssetId { get; set; }
    public List<EffectAssetTable> Tables { get; set; } = new();
    public Dictionary<string, JsonElement>? SourceExtra { get; set; }
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    public static (EffectAsset Asset, List<EffectRecord> Records) FromDocument(Guid id, string source, EffectDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var copy = Clone(document);
        var asset = new EffectAsset
        {
            Id = id, Source = source, MapIndex = copy.MapIndex,
            SheetTextureAssetId = copy.SheetTextureAssetId, SourceExtra = copy.Extra,
            Tables = copy.Effects.Select(table => new EffectAssetTable
            {
                SourceExtra = table.Extra,
                ImageSets = table.ImageSets,
                Clips = table.Animations.Select((animation, index) => new EffectAssetClip
                {
                    Name = $"Clip {index}", Data = animation,
                }).ToList(),
            }).ToList(),
        };
        return (asset, copy.Records);
    }

    public string Serialize() => JsonSerializer.Serialize(this, JsonOptions);
    public static EffectAsset Deserialize(string json) =>
        JsonSerializer.Deserialize<EffectAsset>(json, JsonOptions)
        ?? throw new InvalidDataException("Effect asset is null.");

    public IReadOnlyList<string> Validate(Func<Guid, bool> textureExists)
    {
        ArgumentNullException.ThrowIfNull(textureExists);
        var errors = new List<string>();
        if (Version != CurrentVersion) errors.Add($"Unsupported effect version {Version}.");
        if (Id == Guid.Empty) errors.Add("Asset id is missing.");
        if (Tables == null) { errors.Add("Tables are required."); return errors; }
        var hasImages = false;
        for (var t = 0; t < Tables.Count; t++)
        {
            var table = Tables[t];
            if (table?.Clips == null || table.ImageSets == null)
            {
                errors.Add($"Table {t}: clips and image sets are required.");
                continue;
            }
            var names = new HashSet<string>(StringComparer.Ordinal);
            for (var s = 0; s < table.ImageSets.Count; s++)
            {
                var set = table.ImageSets[s];
                if (set?.Images == null) { errors.Add($"Table {t}, set {s}: images are required."); continue; }
                hasImages |= set.Images.Count != 0;
                foreach (var image in set.Images)
                {
                    if (image == null || image.C?.Length != 8 || image.W <= 0 || image.H <= 0 ||
                        image.U < 0 || image.V < 0 || image.Abr < 0 || image.Abr > 3)
                        errors.Add($"Table {t}, set {s}: invalid quad.");
                }
            }
            foreach (var clip in table.Clips)
            {
                if (clip?.Data == null) { errors.Add($"Table {t}: clip data is required."); continue; }
                if (string.IsNullOrWhiteSpace(clip.Name) || !names.Add(clip.Name))
                    errors.Add($"Table {t}: clip names must be nonempty and unique.");
                var animation = clip.Data;
                if (animation.End != "Loop" && animation.End != "Destroy")
                    errors.Add($"Table {t}, {clip.Name}: invalid end.");
                if (animation.Frames == null || animation.Frames.Length == 0)
                {
                    errors.Add($"Table {t}, {clip.Name}: frames are required.");
                    continue;
                }
                foreach (var frame in animation.Frames)
                {
                    if (frame == null || frame.Length != 2)
                    {
                        errors.Add($"Table {t}, {clip.Name}: frame must contain duration and image set.");
                        continue;
                    }
                    if (frame[0] < 0 || frame[0] > 255)
                        errors.Add($"Table {t}, {clip.Name}: invalid duration {frame[0]}.");
                    if (frame[1] < 0 || frame[1] >= table.ImageSets.Count)
                        errors.Add($"Table {t}, {clip.Name}: image set index {frame[1]} is out of bounds.");
                }
            }
        }
        if ((hasImages || SheetTextureAssetId != null) &&
            (!Guid.TryParse(SheetTextureAssetId, out var guid) || guid == Guid.Empty || !textureExists(guid)))
            errors.Add($"Missing or invalid texture '{SheetTextureAssetId}'.");
        return errors;
    }

    internal EffectDocument ToDocument(List<EffectRecord> records) => new()
    {
        MapIndex = MapIndex, SheetTextureAssetId = SheetTextureAssetId,
        Records = Clone(records), Extra = Clone(SourceExtra),
        Effects = Tables.Select(table => new EffectTable
        {
            Animations = table.Clips.Select(clip => Clone(clip.Data)).ToList(),
            ImageSets = Clone(table.ImageSets), Extra = Clone(table.SourceExtra),
        }).ToList(),
    };

    internal static T Clone<T>(T value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)!;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
}

public sealed class EffectAssetTable
{
    public List<EffectAssetClip> Clips { get; set; } = new();
    public List<EffectImageSet> ImageSets { get; set; } = new();
    public Dictionary<string, JsonElement>? SourceExtra { get; set; }
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public sealed class EffectAssetClip
{
    public string Name { get; set; } = "";
    public EffectAnimation Data { get; set; } = new();
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public static class EffectAssetAdapter
{
    public static EffectBank Build(EffectAsset? local, EffectAsset? global, IReadOnlyList<EffectRecord> records, Func<Guid, bool> textureExists)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(textureExists);
        var errors = new List<string>();
        if (local != null) errors.AddRange(local.Validate(textureExists));
        if (global != null) errors.AddRange(global.Validate(textureExists));
        for (var i = 0; i < records.Count; i++)
        {
            var record = records[i];
            if (record == null) { errors.Add($"Record {i} is null."); continue; }
            var asset = (record.Flags & 0x80) != 0 ? local : global;
            if (asset?.Tables == null || record.Effect < 0 || record.Effect >= asset.Tables.Count ||
                asset.Tables[record.Effect]?.Clips == null || record.Anim < 0 || record.Anim >= asset.Tables[record.Effect].Clips.Count)
                errors.Add($"Record {i}: effect or clip index is out of bounds.");
        }
        if (errors.Count != 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var localDocument = local?.ToDocument(records.ToList());
        if (localDocument == null && records.Count != 0)
            localDocument = new EffectDocument { Records = EffectAsset.Clone(records.ToList()) };
        return new EffectBank(localDocument, global?.ToDocument(new List<EffectRecord>()));
    }
}
