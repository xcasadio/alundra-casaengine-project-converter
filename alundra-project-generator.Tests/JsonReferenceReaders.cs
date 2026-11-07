using System.Globalization;
using System.Text.Json;
using AlundraCasaEngineProjectConverter.Readers;
using AlundraCasaEngineProjectConverter.Writers;

namespace AlundraProjectGenerator.Tests;

// Generated from the generator's own readers at the commit before task T7.1b (git show HEAD:...): the readers that parsed
// data/map_{id}.json, kept here as the REFERENCE the direct readers of the GameMap objects are compared with
// (NativeMapRealDiscTests: the 483 maps, serialized with ExtractionJson exactly as the extractor wrote them).
// Only the JsonElement-based parts are kept; the file access (InputFiles) is dropped.

/// <summary>The pre-T7.1b backdrop reader, on the serialized map.</summary>
public static class JsonBackdropReference
{
    public static BackdropReadResult Read(JsonElement mapRootElement, int mapIndex)
    {
        var document = new BackdropDocument { MapIndex = mapIndex };

        if (!mapRootElement.TryGetProperty("ScrollParameters", out var scrollElement)
            || scrollElement.ValueKind != JsonValueKind.Object)
        {
            return new BackdropReadResult { Document = document };
        }

        var enabled = GetInt(scrollElement, "Infos", "Enabled") != 0;
        document.Enabled = enabled;
        if (!enabled)
        {
            return new BackdropReadResult { Document = document };
        }

        document.AnimNum = GetInt(scrollElement, "Infos", "AnimNum");

        var hasGraphics = scrollElement.TryGetProperty("HasGraphics", out var hasGraphicsElement)
            && hasGraphicsElement.ValueKind == JsonValueKind.True;
        var graphics = GetLong(scrollElement, "Graphics");
        var data = ReadByteArray(scrollElement, "Data");

        // Overlay tint gate (RenderTileOverlayLayer @ 0x8005BA40 - see the class doc on
        // BackdropDocument): Infos.BGColorA != 0 (Enabled is already true here). The color lives at
        // Data[Overlay..Overlay+2] (R,G,B) - Infos.BGColorR/G/B are decoys, never read by the
        // renderer. A pointer that falls outside Data (should not happen on real data, but Data is
        // itself read defensively above) disables the tint rather than throwing.
        var bgColorA = GetInt(scrollElement, "Infos", "BGColorA");
        document.OverlayEnabled = bgColorA != 0;
        if (document.OverlayEnabled)
        {
            var overlayPointer = GetInt(scrollElement, "Overlay");
            if (overlayPointer >= 0 && overlayPointer + 3 <= data.Length)
            {
                document.OverlayColorR = data[overlayPointer];
                document.OverlayColorG = data[overlayPointer + 1];
                document.OverlayColorB = data[overlayPointer + 2];
                document.OverlayBlendMode = bgColorA;
            }
            else
            {
                document.OverlayEnabled = false;
            }
        }
        var tileSheetImageData = ReadByteArray(scrollElement, "TileSheetImageData");
        var paletteWords = ReadPaletteWords(scrollElement);
        var waveLut = ReadIntArray(scrollElement, "WaveLut");
        document.WaveLut = waveLut.Length > 0 ? waveLut : null;

        var modeLayer = ReadModeLayer(scrollElement);
        var layerIsTiles = new bool[2];

        scrollElement.TryGetProperty("LayerInfos", out var layerInfosElement);
        scrollElement.TryGetProperty("Scrollars", out var scrollarsElement);
        scrollElement.TryGetProperty("Cellulars", out var cellularsElement);
        scrollElement.TryGetProperty("Cells", out var cellsElement);

        for (var layerId = 0; layerId < 2; layerId++)
        {
            var mode = modeLayer[layerId];
            var layer = new BackdropLayerDocument
            {
                LayerId = layerId,
                DepthOrder = layerId == 0 ? 1 : 0,
                Mode = mode switch { 1 => "Tiles", 2 => "Cellular", _ => "Disabled" },
            };

            if (TryGetIndex(layerInfosElement, layerId, out var layerInfoElement))
            {
                layer.AnimTimer = GetInt(layerInfoElement, "AnimTimer");
                layer.BlendMode = GetInt(layerInfoElement, "BlendMode");
                layer.Ground = GetInt(layerInfoElement, "Ground") != 0;
            }

            if (mode == 1 && hasGraphics)
            {
                layerIsTiles[layerId] = true;
                layer.Width = BackdropReader.CanvasWidth;
                layer.Height = BackdropReader.CanvasHeight;

                if (TryGetIndex(scrollarsElement, layerId, out var scrollarElement))
                {
                    layer.Scrollar = new BackdropScrollarDocument
                    {
                        FactorXNum = GetInt(scrollarElement, "FactorXNum"),
                        FactorXDenom = GetInt(scrollarElement, "FactorXDenom"),
                        FactorYNum = GetInt(scrollarElement, "FactorYNum"),
                        FactorYDenom = GetInt(scrollarElement, "FactorYDenom"),
                        ScrollXSpeed = GetInt(scrollarElement, "ScrollXSpeed"),
                        ScrollXPeriod = GetInt(scrollarElement, "ScrollXPeriod"),
                        ScrollYSpeed = GetInt(scrollarElement, "ScrollYSpeed"),
                        ScrollYPeriod = GetInt(scrollarElement, "ScrollYPeriod"),
                    };
                }
            }
            else if (mode == 2)
            {
                if (TryGetIndex(cellularsElement, layerId, out var cellularElement))
                {
                    var cellular = new BackdropCellularDocument
                    {
                        CountBase = GetInt(cellularElement, "CountBase"),
                        AWaveY = GetInt(cellularElement, "AWaveY"),
                        AWavePhase = GetInt(cellularElement, "AWavePhase"),
                        AWaveAmp = GetInt(cellularElement, "AWaveAmp"),
                        BWaveY = GetInt(cellularElement, "BWaveY"),
                        BWavePhase = GetInt(cellularElement, "BWavePhase"),
                        BWaveWeight = GetInt(cellularElement, "BWaveWeight"),
                        Divisions = GetInt(cellularElement, "Divisions"),
                    };

                    if (TryGetIndex(cellsElement, layerId, out var cellsForLayerElement)
                        && cellsForLayerElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var cellElement in cellsForLayerElement.EnumerateArray())
                        {
                            cellular.Cells.Add(new BackdropCellDocument
                            {
                                PalDex = GetInt(cellElement, "PalDex"),
                                U0 = GetInt(cellElement, "U0"),
                                V0 = GetInt(cellElement, "V0"),
                                U1 = GetInt(cellElement, "U1"),
                                V1 = GetInt(cellElement, "V1"),
                                Type = GetInt(cellElement, "Type"),
                                X0 = GetInt(cellElement, "X0"),
                                Y0 = GetInt(cellElement, "Y0"),
                                CamXNum = GetInt(cellElement, "CamXNum"),
                                CamXDen = GetInt(cellElement, "CamXDen"),
                                CamYNum = GetInt(cellElement, "CamYNum"),
                                CamYDen = GetInt(cellElement, "CamYDen"),
                                DX = GetInt(cellElement, "DX"),
                                PeriodX = GetInt(cellElement, "PeriodX"),
                                DY = GetInt(cellElement, "DY"),
                                PeriodY = GetInt(cellElement, "PeriodY"),
                            });
                        }
                    }

                    layer.Cellular = cellular;
                }
            }

            document.Layers.Add(layer);
        }

        return new BackdropReadResult
        {
            Document = document,
            TileSheetImageData = tileSheetImageData,
            PaletteWords = paletteWords,
            Data = data,
            HasGraphics = hasGraphics,
            Graphics = graphics,
            LayerIsTiles = layerIsTiles,
        };
    }

    private static int[] ReadModeLayer(JsonElement scrollElement)
    {
        var modeLayer = new int[2];
        if (scrollElement.TryGetProperty("Infos", out var infosElement)
            && infosElement.TryGetProperty("ModeLayer", out var modeLayerElement)
            && modeLayerElement.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var element in modeLayerElement.EnumerateArray())
            {
                if (index >= 2)
                {
                    break;
                }

                modeLayer[index++] = element.GetInt32();
            }
        }

        return modeLayer;
    }

    private static ushort[][] ReadPaletteWords(JsonElement scrollElement)
    {
        if (!scrollElement.TryGetProperty("PaletteWords", out var paletteWordsElement)
            || paletteWordsElement.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<ushort[]>();
        }

        var palettes = new List<ushort[]>();
        foreach (var paletteElement in paletteWordsElement.EnumerateArray())
        {
            var colors = new List<ushort>();
            foreach (var colorElement in paletteElement.EnumerateArray())
            {
                colors.Add((ushort)colorElement.GetInt32());
            }

            palettes.Add(colors.ToArray());
        }

        return palettes.ToArray();
    }

    private static byte[] ReadByteArray(JsonElement scrollElement, string propertyName)
    {
        if (!scrollElement.TryGetProperty(propertyName, out var arrayElement)
            || arrayElement.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<byte>();
        }

        var bytes = new byte[arrayElement.GetArrayLength()];
        var index = 0;
        foreach (var element in arrayElement.EnumerateArray())
        {
            bytes[index++] = (byte)element.GetInt32();
        }

        return bytes;
    }

    private static int[] ReadIntArray(JsonElement scrollElement, string propertyName)
    {
        if (!scrollElement.TryGetProperty(propertyName, out var arrayElement)
            || arrayElement.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<int>();
        }

        var values = new int[arrayElement.GetArrayLength()];
        var index = 0;
        foreach (var element in arrayElement.EnumerateArray())
        {
            values[index++] = element.GetInt32();
        }

        return values;
    }

    private static bool TryGetIndex(JsonElement arrayElement, int index, out JsonElement result)
    {
        result = default;
        if (arrayElement.ValueKind != JsonValueKind.Array || index >= arrayElement.GetArrayLength())
        {
            return false;
        }

        var current = 0;
        foreach (var element in arrayElement.EnumerateArray())
        {
            if (current == index)
            {
                result = element;
                return true;
            }

            current++;
        }

        return false;
    }

    private static int GetInt(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt32()
            : 0;
    }

    private static int GetInt(JsonElement element, string objectName, string propertyName)
    {
        return element.TryGetProperty(objectName, out var objectElement)
            ? GetInt(objectElement, propertyName)
            : 0;
    }

    private static long GetLong(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetInt64()
            : 0;
    }
}

/// <summary>The pre-T7.1b event code reader, on the serialized map.</summary>
public static class JsonEventCodeReference
{
    public static EventCodeDocument Read(JsonElement mapRootElement, int mapIndex)
    {
        var document = new EventCodeDocument { MapIndex = mapIndex };

        if (!mapRootElement.TryGetProperty("SpriteInfo", out var spriteInfoElement)
            || spriteInfoElement.ValueKind != JsonValueKind.Object)
        {
            return document;
        }

        if (spriteInfoElement.TryGetProperty("Header", out var headerElement)
            && headerElement.ValueKind == JsonValueKind.Object)
        {
            document.Header = ReadHeader(headerElement);
        }

        if (!spriteInfoElement.TryGetProperty("EventCodes", out var eventCodesElement)
            || eventCodesElement.ValueKind != JsonValueKind.Object)
        {
            return document;
        }

        document.EventCodesATable = ReadIntArray(eventCodesElement, "EventCodesATable");
        document.EventCodesBTable = ReadIntArray(eventCodesElement, "EventCodesBTable");
        document.EventCodesCTable = ReadIntArray(eventCodesElement, "EventCodesCTable");
        document.EventCodesDTable = ReadIntArray(eventCodesElement, "EventCodesDTable");
        document.EventCodesETable = ReadIntArray(eventCodesElement, "EventCodesETable");
        document.EventCodesFTable = ReadIntArray(eventCodesElement, "EventCodesFTable");
        document.Codes = ReadIntArray(eventCodesElement, "Codes");

        return document;
    }

    private static EventCodeHeader ReadHeader(JsonElement headerElement)
    {
        return new EventCodeHeader
        {
            EventCodeAddress = ReadInt32(headerElement, "EventCodeAddress"),
            EventCodesAPointer = ReadInt32(headerElement, "EventCodesAPointer"),
            EventCodesASize = ReadInt32(headerElement, "EventCodesASize"),
            EventCodesBPointer = ReadInt32(headerElement, "EventCodesBPointer"),
            EventCodesBSize = ReadInt32(headerElement, "EventCodesBSize"),
            EventCodesCPointer = ReadInt32(headerElement, "EventCodesCPointer"),
            EventCodesCSize = ReadInt32(headerElement, "EventCodesCSize"),
            EventCodesDPointer = ReadInt32(headerElement, "EventCodesDPointer"),
            EventCodesDSize = ReadInt32(headerElement, "EventCodesDSize"),
            EventCodesEPointer = ReadInt32(headerElement, "EventCodesEPointer"),
            EventCodesESize = ReadInt32(headerElement, "EventCodesESize"),
            EventCodesFPointer = ReadInt32(headerElement, "EventCodesFPointer"),
            EventCodesFSize = ReadInt32(headerElement, "EventCodesFSize"),
            EventCodesFAndRemainingSize = ReadInt32(headerElement, "EventCodesFAndRemainingSize"),
        };
    }

    private static int ReadInt32(JsonElement parentElement, string propertyName)
    {
        return parentElement.TryGetProperty(propertyName, out var element)
               && element.ValueKind == JsonValueKind.Number
            ? element.GetInt32()
            : 0;
    }

    private static int[] ReadIntArray(JsonElement parentElement, string propertyName)
    {
        if (!parentElement.TryGetProperty(propertyName, out var element)
            || element.ValueKind != JsonValueKind.Array)
        {
            return Array.Empty<int>();
        }

        var values = new int[element.GetArrayLength()];
        var index = 0;
        foreach (var valueElement in element.EnumerateArray())
        {
            values[index++] = valueElement.GetInt32();
        }

        return values;
    }
}

/// <summary>The pre-T7.1b wall tile merge of the cell metadata reader, on the serialized map.</summary>
public static class JsonWallTileReference
{
    public static void MergeWallTiles(CellMetadataDocument document, JsonDocument jsonDocument)
    {
        var mapTilesElement = jsonDocument.RootElement.GetProperty("Map").GetProperty("MapTiles");

        var index = 0;
        foreach (var tileElement in mapTilesElement.EnumerateArray())
        {
            if (index >= document.CellCount)
            {
                break;
            }

            if (tileElement.TryGetProperty("WallTiles", out var wallTilesElement)
                && wallTilesElement.ValueKind == JsonValueKind.Object)
            {
                var tilesElement = wallTilesElement.GetProperty("Tiles");
                var tiles = new int[tilesElement.GetArrayLength()];
                var tileIndex = 0;
                foreach (var tileIdElement in tilesElement.EnumerateArray())
                {
                    tiles[tileIndex++] = tileIdElement.GetInt32();
                }

                document.WallTiles[index.ToString(CultureInfo.InvariantCulture)] = new WallTileStack
                {
                    Offset = wallTilesElement.GetProperty("Offset").GetInt32(),
                    Tiles = tiles,
                };
            }

            index++;
        }
    }
}

/// <summary>The pre-T7.1b world object counters, on the serialized map.</summary>
public static class JsonObjectCountReference
{
    public static WorldWriter.MapObjectCounts Count(JsonElement root)
    {

        var entities = 0;
        var entitiesEnabled = 0;
        if (root.TryGetProperty("SpriteInfo", out var spriteInfo)
            && spriteInfo.TryGetProperty("Entities", out var entitiesHolder)
            && entitiesHolder.TryGetProperty("Entities", out var entityArray)
            && entityArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var entityElement in entityArray.EnumerateArray())
            {
                if (entityElement.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                entities++;
                if (entityElement.TryGetProperty("IsEnabled", out var isEnabled) && isEnabled.GetInt32() != 0)
                {
                    entitiesEnabled++;
                }
            }
        }

        var mapEvents = 0;
        if (root.TryGetProperty("SpriteInfo", out var spriteInfoForEvents)
            && spriteInfoForEvents.TryGetProperty("MapEvents", out var mapEventsHolder)
            && mapEventsHolder.TryGetProperty("Records", out var recordArray)
            && recordArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var recordElement in recordArray.EnumerateArray())
            {
                if (recordElement.ValueKind == JsonValueKind.Object)
                {
                    mapEvents++;
                }
            }
        }

        var portals = 0;
        if (root.TryGetProperty("Info", out var info)
            && info.TryGetProperty("Portals", out var portalArray)
            && portalArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var portalElement in portalArray.EnumerateArray())
            {
                if (portalElement.ValueKind == JsonValueKind.Object
                    && portalElement.TryGetProperty("DestMapId", out var destMapId)
                    && destMapId.GetInt32() != 0)
                {
                    portals++;
                }
            }
        }

        return new WorldWriter.MapObjectCounts(entities, entitiesEnabled, portals, mapEvents);
    }
}
