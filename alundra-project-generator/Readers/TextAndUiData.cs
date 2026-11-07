using System.Drawing;
using AlundraDataExtractor;
using AlundraEngine.Balance;
using AlundraExtraction;

namespace AlundraCasaEngineProjectConverter.Readers;

/// <summary>One PNG of the text and interface family: the file name the extractor gave it and its encoded bytes.</summary>
public sealed record NamedPng(string FileName, byte[] Bytes);

/// <summary>
/// Plan task T4.1b (D1): everything the text and interface family needs, taken straight from the analyser objects of a
/// <see cref="DefaultExtractionContext"/> with the compute methods of <see cref="TextAndUiExtraction"/>. There is no
/// intermediate file of this family, not even in memory: no JSON is serialized and parsed back, and no PNG is decoded back
/// (the wind atlas is kept as the <see cref="Bitmap"/> the compute method returned). The PNGs are encoded once, by
/// <see cref="ExtractionImages.EncodePng"/>, the encoder the extractor used for the files these bytes replace.
///
/// What each member replaces (mapping.md, section 2.1: the JSON property path is the member chain):
///  - Font3Records: ui/font3.json (256 records: Code, X, Y, Width, Height, Palette);
///  - Font3Png: ui/font3.png (FONT3.TIM decoded with entry 8 of WIND.CL);
///  - WindImage, WindPng, WindTiles: ui/wind.png and ui/wind.json (tiles ordered by (U0, V0));
///  - MemoryCardPngs: memorycard/memorycardframe{1,2,3}.png; ClosingPngs: closing/*.png; LoadingScreenPng: data/loading_screen.png;
///  - Balance: data/BALANCE.BIN.json (the BalanceBin object);
///  - EtcStrings: data/ETC_RES.R.json (ETC_RES.R strings by offset, ordered by key; a null value is an empty slot).
///
/// Everything is computed in <see cref="Create"/>, before the default extraction runs, which is the state the extractor
/// computed the same values in (it wrote this family first).
/// </summary>
public sealed class TextAndUiData : IDisposable
{
    /// <summary>The entry of the CLUT table font3 is drawn with (TextAndUiExtraction.DecodeFont3WithWindClut).</summary>
    public const int Font3WindClutEntry = 8;

    public TextAndUiData(
        IReadOnlyList<FontCharTile> font3Records,
        byte[] font3Png,
        Bitmap windImage,
        byte[] windPng,
        IReadOnlyList<SpriteSheetTile> windTiles,
        IReadOnlyList<NamedPng> memoryCardPngs,
        IReadOnlyList<NamedPng> closingPngs,
        byte[] loadingScreenPng,
        BalanceBin balance,
        IReadOnlyDictionary<int, string?> etcStrings)
    {
        Font3Records = font3Records;
        Font3Png = font3Png;
        WindImage = windImage;
        WindPng = windPng;
        WindTiles = windTiles;
        MemoryCardPngs = memoryCardPngs;
        ClosingPngs = closingPngs;
        LoadingScreenPng = loadingScreenPng;
        Balance = balance;
        EtcStrings = etcStrings;
    }

    public IReadOnlyList<FontCharTile> Font3Records { get; }

    public byte[] Font3Png { get; }

    /// <summary>The 256x256 wind atlas as computed (32bpp ARGB); owned by this object.</summary>
    public Bitmap WindImage { get; }

    public byte[] WindPng { get; }

    /// <summary>The wind tiles in the order of ui/wind.json: ordered by (U0, V0).</summary>
    public IReadOnlyList<SpriteSheetTile> WindTiles { get; }

    public IReadOnlyList<NamedPng> MemoryCardPngs { get; }

    public IReadOnlyList<NamedPng> ClosingPngs { get; }

    public byte[] LoadingScreenPng { get; }

    public BalanceBin Balance { get; }

    /// <summary>ETC_RES.R strings by offset, in key order; null is an empty slot.</summary>
    public IReadOnlyDictionary<int, string?> EtcStrings { get; }

    public static TextAndUiData Create(DefaultExtractionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var memoryCardFrames = TextAndUiExtraction.ComputeMemoryCardFrames(context.AlunCdExe);
        var memoryCardPngs = new List<NamedPng>(memoryCardFrames.Length);
        for (var i = 0; i < memoryCardFrames.Length; i++)
        {
            memoryCardPngs.Add(new NamedPng($"memorycardframe{i + 1}.png", ExtractionImages.EncodePng(memoryCardFrames[i])));
        }

        var closingPngs = new List<NamedPng>();
        foreach (var (fileName, image) in TextAndUiExtraction.ComputeClosingImages(context.ClosingExeInspector))
        {
            closingPngs.Add(new NamedPng(fileName, ExtractionImages.EncodePng(image)));
        }

        byte[] font3Png;
        using (var font3Page = TextAndUiExtraction.DecodeFont3WithWindClut(context.Font3Tim, context.WindCl, Font3WindClutEntry))
        {
            font3Png = ExtractionImages.EncodePng(font3Page);
        }

        var font3Records = TextAndUiExtraction.ComputeFont3Records();
        var (windImage, windTiles) = TextAndUiExtraction.ComputeWind(context.Font3, context.GameEngine.StaticVariables);
        var windPng = ExtractionImages.EncodePng(windImage);
        var etcStrings = TextAndUiExtraction.ComputeSortedEtcStrings(context.EtcRes);
        var loadingScreenPng = ExtractionImages.EncodePng(TextAndUiExtraction.ComputeLoadingScreen(context.GameEngine.DatasBin));

        return new TextAndUiData(
            font3Records, font3Png, windImage, windPng, windTiles, memoryCardPngs, closingPngs, loadingScreenPng,
            context.BalanceBin, etcStrings!);
    }

    public void Dispose() => WindImage.Dispose();
}
