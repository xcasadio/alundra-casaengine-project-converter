using CasaEngine.EditorServices;
using CasaEngine.Framework.Assets;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;

namespace AlundraCasaEngineProjectConverter.Writers;

/// <summary>
/// Shared texture import used by every phase that needs a PNG to become referenceable by a
/// CasaEngine asset (Phase 3 spritesheets, Phase 7 UI textures).
///
/// A CasaEngine texture is two catalog entries, not one:
///  - the raw PNG itself, so the asset pipeline can find the actual image bytes;
///  - a .texture wrapper document pointing at the raw entry and carrying the sampler state.
/// Consumers such as SpriteData.SpriteSheetAssetId reference the WRAPPER id, never the raw PNG id,
/// which is why EnsureTexture returns the wrapper's id.
///
/// PNGs are copied verbatim: the extractor already produced engine-ready RGBA images, so
/// re-encoding would only risk changing pixels.
/// </summary>
public static class TextureAssetWriter
{
    /// <summary>
    /// Copies <paramref name="sourcePngPath"/> into <paramref name="relativeDirectory"/> under the
    /// output root, registers the raw PNG and its .texture wrapper in the asset catalog, and
    /// returns the wrapper asset id. <paramref name="cache"/> is keyed by source path so repeated
    /// calls for the same PNG reuse the same pair of catalog entries; the caller owns the cache so
    /// it can also use its final Count as a "distinct textures imported" counter.
    /// </summary>
    public static Guid EnsureTexture(
        string sourcePngPath,
        string relativeDirectory,
        string outputDirectory,
        Dictionary<string, Guid> cache)
    {
        if (cache.TryGetValue(sourcePngPath, out var existingId))
        {
            return existingId;
        }

        // The PNG is either a file of the input folder (the in-memory store) or one the caller baked into a temporary folder.
        var isInputFile = InputFiles.IsUnderRoot(sourcePngPath);
        if (!(isInputFile ? InputFiles.Exists(sourcePngPath) : File.Exists(sourcePngPath)))
        {
            throw new FileNotFoundException("Texture PNG not found.", sourcePngPath);
        }

        var fileName = Path.GetFileName(sourcePngPath);
        var targetDirectory = Path.Combine(outputDirectory, relativeDirectory);
        Directory.CreateDirectory(targetDirectory);
        if (isInputFile)
        {
            InputFiles.CopyToFile(sourcePngPath, Path.Combine(targetDirectory, fileName));
        }
        else
        {
            File.Copy(sourcePngPath, Path.Combine(targetDirectory, fileName), overwrite: true);
        }

        return RegisterTexture(sourcePngPath, fileName, relativeDirectory, cache);
    }

    /// <summary>
    /// T4.1b: same as the file overload for a PNG that is not a file of the input folder: the already encoded bytes are written
    /// into <paramref name="relativeDirectory"/> under <paramref name="fileName"/> (byte for byte, nothing is re-encoded), then
    /// registered the same way. <paramref name="cacheKey"/> plays the role the source path plays in the file overload.
    /// </summary>
    public static Guid EnsureTexture(
        string cacheKey,
        string fileName,
        byte[] pngBytes,
        string relativeDirectory,
        string outputDirectory,
        Dictionary<string, Guid> cache)
    {
        if (cache.TryGetValue(cacheKey, out var existingId))
        {
            return existingId;
        }

        var targetDirectory = Path.Combine(outputDirectory, relativeDirectory);
        Directory.CreateDirectory(targetDirectory);
        File.WriteAllBytes(Path.Combine(targetDirectory, fileName), pngBytes);

        return RegisterTexture(cacheKey, fileName, relativeDirectory, cache);
    }

    private static Guid RegisterTexture(
        string cacheKey, string fileName, string relativeDirectory, Dictionary<string, Guid> cache)
    {
        var rawRelativePath = Path.Combine(relativeDirectory, fileName);
        var rawName = Path.GetFileNameWithoutExtension(fileName);
        var rawAssetInfo = new AssetInfo(Ids.For("texture-raw:" + rawRelativePath)) { Name = rawName, FileName = rawRelativePath };
        EditorAssetCatalogService.Add(rawAssetInfo);

        var wrapperRelativePath = Path.ChangeExtension(rawRelativePath, ".texture");
        var wrapperId = Ids.For("texture-wrapper:" + wrapperRelativePath);
        var wrapperDocument = new JObject
        {
            ["id"] = wrapperId.ToString(),
            ["name"] = rawName,
            ["texture_asset_id"] = rawAssetInfo.Id.ToString(),
            // Every texture this writer imports is pixel art (sprite/UI/font atlases, backdrop and
            // navigation tileset textures) drawn at whatever fractional screen position the entity or
            // camera lands on. AnisotropicWrap (linear filtering + wrap addressing) interpolated
            // between texels whenever that position wasn't texel-aligned, producing a moving/stopping
            // sprite that blurred while it moved and sharpened the instant it settled - visible on real
            // entities (map 389 intro: the sailor on stairs, the gull in flight). Wrap addressing was
            // also simply wrong for an atlas: it can sample across into a neighbouring atlas cell at
            // the edges. PointClamp (nearest-neighbour, clamp addressing) matches the original PSX
            // renderer's own always-integer-pixel sprite placement and is what the engine's own
            // TileMapSurfaceComponent doc already recommends for this art (see that file's class doc).
            ["sampler_state"] = SaveSamplerState(SamplerState.PointClamp),
        };
        EditorAssetWriterService.SaveDocument(wrapperRelativePath, wrapperDocument);
        EditorAssetCatalogService.Add(new AssetInfo(wrapperId) { Name = rawName, FileName = wrapperRelativePath });

        cache[cacheKey] = wrapperId;
        return wrapperId;
    }

    // Mirrors CasaEngine.EditorServices.EditorJsonSaveHelper.Save(this SamplerState, JObject),
    // which is internal to that assembly and so not callable from here. Texture.Load() reads
    // every one of these fields unconditionally (JsonHelper.GetSamplerState) - a wrapper missing
    // any of them throws inside AssetLoader<Texture>.LoadAsset, which swallows the exception and
    // returns null, surfacing only as "IAssetLoader can't load ...texture" in the editor.
    private static JObject SaveSamplerState(SamplerState samplerState)
    {
        var borderColorObject = new JObject
        {
            ["r"] = samplerState.BorderColor.R,
            ["g"] = samplerState.BorderColor.G,
            ["b"] = samplerState.BorderColor.B,
            ["a"] = samplerState.BorderColor.A,
        };

        return new JObject
        {
            ["texture_filter"] = samplerState.Filter.ToString(),
            ["address_u"] = samplerState.AddressU.ToString(),
            ["address_v"] = samplerState.AddressV.ToString(),
            ["address_w"] = samplerState.AddressW.ToString(),
            ["border_color"] = borderColorObject,
            ["max_anisotropy"] = samplerState.MaxAnisotropy,
            ["max_mip_level"] = samplerState.MaxMipLevel,
            ["mip_map_level_of_detail_bias"] = samplerState.MipMapLevelOfDetailBias,
            ["comparison_function"] = samplerState.ComparisonFunction.ToString(),
            ["filter_mode"] = samplerState.FilterMode.ToString(),
        };
    }
}
