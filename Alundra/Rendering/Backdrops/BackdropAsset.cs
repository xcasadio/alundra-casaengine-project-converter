#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using CasaEngine.Framework.Rendering.CellularLayers;
using CasaEngine.Framework.Rendering.ScrollingLayers;

namespace Alundra.Rendering.Backdrops;

/// <summary>Authoring data only; the runtime continues to load historical companions.</summary>
public sealed class BackdropAsset
{
    public const int CurrentVersion = 1;
    public int Version { get; set; } = CurrentVersion;
    public Guid Id { get; set; }
    public string Source { get; set; } = "";
    public BackdropDocument Parameters { get; set; } = new();
    public List<BackdropAssetLayer> Layers { get; set; } = new();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }

    public static BackdropAsset FromDocument(Guid id, string source, BackdropDocument document)
    {
        var copy = Clone(document);
        var asset = new BackdropAsset { Id = id, Source = source, Parameters = copy };
        asset.Layers = copy.Layers.Select(layer => new BackdropAssetLayer
        {
            Name = $"Layer {layer.LayerId}",
            Data = layer,
        }).ToList();
        copy.Layers = new();
        return asset;
    }

    public string Serialize() => JsonSerializer.Serialize(this, JsonOptions);

    public static BackdropAsset Deserialize(string json) =>
        JsonSerializer.Deserialize<BackdropAsset>(json, JsonOptions)
        ?? throw new InvalidDataException("Backdrop asset is null.");

    public IReadOnlyList<string> Validate(Func<Guid, bool> textureExists)
    {
        ArgumentNullException.ThrowIfNull(textureExists);
        var errors = new List<string>();
        if (Version != CurrentVersion) errors.Add($"Unsupported backdrop version {Version}.");
        if (Id == Guid.Empty) errors.Add("Asset id is missing.");
        if (Parameters == null || Layers == null)
        {
            errors.Add("Parameters and layers are required.");
            return errors;
        }

        if (Parameters.Layers == null || Parameters.Layers.Count != 0)
            errors.Add("Parameters.Layers must be empty; layers belong in the ordered asset list.");
        if (Parameters.WaveLut != null && Parameters.WaveLut.Length != 256)
            errors.Add("WaveLut must contain exactly 256 entries.");
        if (Parameters.CellularSheetTextureAssetIds?.Length > 8)
            errors.Add("There can be at most eight cellular palette textures.");

        var names = new HashSet<string>(StringComparer.Ordinal);
        var ids = new HashSet<int>();
        void CheckTexture(string? value, string location)
        {
            if (!Guid.TryParse(value, out var guid) || guid == Guid.Empty || !textureExists(guid))
                errors.Add($"{location}: missing or invalid texture '{value}'.");
        }
        if (Parameters.CellularSheetTextureAssetIds != null)
            for (var i = 0; i < Parameters.CellularSheetTextureAssetIds.Length; i++)
                if (Parameters.CellularSheetTextureAssetIds[i] != null)
                    CheckTexture(Parameters.CellularSheetTextureAssetIds[i], $"Palette {i}");

        foreach (var layer in Layers)
        {
            if (layer?.Data == null)
            {
                errors.Add("Layer data is required.");
                continue;
            }

            var data = layer.Data;
            if (string.IsNullOrWhiteSpace(layer.Name) || !names.Add(layer.Name))
                errors.Add("Layer names must be nonempty and unique.");
            if (!ids.Add(data.LayerId)) errors.Add($"Duplicate layer id {data.LayerId}.");
            if (data.Mode == "Tiles")
            {
                if (data.Scrollar == null) errors.Add($"{layer.Name}: scroll parameters are required.");
                CheckTexture(data.TextureAssetId, layer.Name);
                if (data.FrameTextureAssetIds != null)
                    foreach (var texture in data.FrameTextureAssetIds) CheckTexture(texture, layer.Name);
            }
            else if (data.Mode == "Cellular")
            {
                if (data.Cellular?.Cells == null)
                {
                    errors.Add($"{layer.Name}: cells are required.");
                    continue;
                }
                if (data.Cellular.Cells.Count > CellularLayerService.CellMax)
                    errors.Add($"{layer.Name}: too many cells.");

                foreach (var cell in data.Cellular.Cells)
                {
                    if (cell == null)
                    {
                        errors.Add($"{layer.Name}: cell is null.");
                        continue;
                    }
                    var sheets = Parameters.CellularSheetTextureAssetIds;
                    if (cell.PalDex < 0 || cell.PalDex >= 8 || sheets == null || cell.PalDex >= sheets.Length)
                        errors.Add($"{layer.Name}: palette index {cell.PalDex} is out of bounds.");
                    else if (sheets[cell.PalDex] == null)
                        errors.Add($"{layer.Name}: missing texture for palette {cell.PalDex}.");
                    if (cell.U0 < 0 || cell.U1 > 255 || cell.U0 > cell.U1 ||
                        cell.V0 < 0 || cell.V1 > 255 || cell.V0 > cell.V1)
                        errors.Add($"{layer.Name}: cell texture window is out of bounds.");
                    if (!Enum.IsDefined(typeof(CellularCellType), cell.Type))
                        errors.Add($"{layer.Name}: invalid cell type {cell.Type}.");
                    if (cell.Type == (int)CellularCellType.WaveX && Parameters.WaveLut?.Length != 256)
                        errors.Add($"{layer.Name}: WaveX requires a 256-entry WaveLut.");
                }
            }
            else
                errors.Add($"{layer.Name}: unsupported mode '{data.Mode}'.");
        }
        return errors;
    }

    internal BackdropDocument ToDocument()
    {
        var document = Clone(Parameters);
        document.Layers = Layers.Where(layer => layer.Enabled).Select(layer => Clone(layer.Data)).ToList();
        return document;
    }

    private static T Clone<T>(T value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, JsonOptions), JsonOptions)
        ?? throw new InvalidDataException("Could not clone backdrop data.");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
}

public sealed class BackdropAssetLayer
{
    public string Name { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public BackdropLayerData Data { get; set; } = new();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public static class BackdropAssetAdapter
{
    public static (ScrollingLayerDefinition[] Layers, CellularLayerDefinition[] Cells,
        ScrollingTintDefinition? Tint, ScrollingLayerConfiguration Configuration, int[]? WaveLut)
        Build(BackdropAsset asset, Func<Guid, bool> textureExists)
    {
        ArgumentNullException.ThrowIfNull(asset);
        var errors = asset.Validate(textureExists);
        if (errors.Count != 0) throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var document = asset.ToDocument();
        var (layers, tint, configuration) = BackdropStage.BuildDefinitions(document);
        return (layers, BackdropStage.BuildCellularDefinitions(document), tint, configuration, document.WaveLut);
    }
}
