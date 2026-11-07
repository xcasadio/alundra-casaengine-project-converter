# PsxDiscImage

A standalone C# library (`net9.0`, base class library only) that reads PlayStation 1 disc images: the cue sheet, the
tracks, raw and cooked sectors (Mode 1, Mode 2 Form 1 and Form 2), the ISO 9660 file system with its CD-ROM XA
attributes, and the files, either as user data (2048 bytes per sector) or as raw sectors (2352 bytes per sector,
Form 2 payload included). It contains no Alundra code. Decisions: ADR-0136 (`docs/decisions/`).

## What it reads

| Input | How it is recognised |
|---|---|
| `.cue` + one or more BINARY files | extension `.cue` (any case); the files are resolved relative to the folder of the cue sheet |
| a lone raw `.bin` / `.img` | content: sync pattern (`00 FF x10 00`) and the same mode byte, 1 or 2, in sectors 0 and 16 |
| a lone cooked `.iso` (2048-byte sectors) | content: the signature `CD001` at byte `16 * 2048 + 1` |

Never by size: a cooked image whose size is a multiple of 301 056 bytes is not mistaken for a raw one.

- Track modes: `MODE2/2352`, `MODE1/2352`, `MODE1/2048` and `AUDIO`. Audio tracks are listed, not decoded.
- Cue commands: several `FILE` and `TRACK`, `INDEX 00`/`01`..., `PREGAP`, `POSTGAP`, `FLAGS`, `ISRC`, `CATALOG`,
  `CDTEXTFILE`, `TITLE`, `PERFORMER`, `SONGWRITER`; `REM` is ignored. The grammar follows cueparser (case-insensitive
  keywords, quotes, errors with a line number) with two deliberate differences: `MODE1/2048` is accepted, and a bare
  `REM` ended by a lone LF does not swallow the next line.
- ISO 9660 with CD-ROM XA records (attributes, file number), directories over several sectors, names without `;n`.
- Mode 2 raw sectors are classified Form 1, Form 2 or "undetermined" (the two copies of the subheader differ: no form is
  guessed). EDC and ECC (P/Q parity) of Mode 2 sectors can be checked; nothing is corrected.

## API by namespace

All members below exist in the code; XML documentation comments carry the detail.

- `PsxDiscImage.Images`
  - `DiscImage` (`IDisposable`, not thread-safe): `Open(path)`, `Format` (`DiscImageFormat`: `Cue`, `RawBin`,
    `CookedIso`), `Tracks` (`DiscTrack`: `Number`, `Mode`, `IsAudio`, `SectorSize`, `StartLba`, `PregapStartLba`,
    `Indices`, `Length`, `Postgap`, `PregapStored`, `FilePath`), `TotalSectors`, `TrackAt(lba)`, `IsStored(lba)`,
    `ReadRawSector(lba, destination)`, `ReadUserData(lba, destination)` -> `UserDataRead` (`Status`
    `DataSectorStatus`, `Info`, `Kind`, `Length`), `MaxUserDataLength` (2324).
  - `DiscImageFormatException`.
- `PsxDiscImage.Iso9660`
  - `Iso9660FileSystem`: `Read(image)`, `Volume` (`PrimaryVolumeDescriptor`), `Root`, `Entries`, `Files`, `Find(path)`
    (case-insensitive, `/` or `\`), `ImageLba(isoLba)`, `OpenUserData(entry)`, `OpenRawSectors(entry)`,
    `EnumerateSectors(entry)` -> `IsoFileSector` (`Index`, `ImageLba`, `Info`).
  - `IsoEntry` (`Path`, `Name`, `Version`, `Lba`, `Size`, `IsDirectory`, `Xa`, `HasXa`, `SectorCount`), `XaRecord`
    (`GroupId`, `UserId`, `Attributes`, `FileNumber`, `IsForm1`, `IsForm2`, `IsInterleaved`, `IsCdda`, `IsDirectory`),
    `Iso9660Exception`.
- `PsxDiscImage.Sectors`
  - `RawSector`: `HasSync`, `Classify(sector, lba)` -> `SectorInfo` (`Kind` `SectorKind`, `HeaderMsf`, `ModeByte`,
    `HeaderMsfMismatch`, `SubHeader`, `SubHeaderCopy`).
  - `XaSubHeader` (`FileNumber`, `Channel`, `Submode` `XaSubmode`, `CodingInfo`, `IsForm2`, `Has`), `Msf`
    (MSF <-> LBA, absolute MSF = LBA + 150, BCD), `SectorSizes` (constants).
  - `EdcEcc.Check(sector)` -> `SectorCheck` (`Edc` `EdcResult`, `Ecc` `EccResult`); `EdcEcc.Compute(sector)` fills
    the EDC and parity of a sector under construction.
- `PsxDiscImage.Cue`: `CueSheetParser.Parse(text)` -> `CueSheet` (`CueFile`, `CueTrack`, `CueIndex`), `DiscLayout.Compute`
  (absolute index LBAs, file offsets, stored sector size, pregap), `CueParseException` (with `Line`),
  `DiscLayoutException`. `DiscImage.Open` calls them; use them directly only to inspect a sheet.

## Usage

The snippets continue one another (same scope). They need these namespaces, and `path` is the image
(`.cue`, `.bin` or `.iso`). They are compiled by `PsxDiscImage.Tests/ReadmeExamplesTests.cs`.

```csharp
using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;
using PsxDiscImage.Sectors;
```

Open an image and read the ISO 9660 tree:

```csharp
using DiscImage image = DiscImage.Open(path);
foreach (DiscTrack track in image.Tracks)
{
    Console.WriteLine($"track {track.Number} {track.Mode} start={track.StartLba} length={track.Length}");
}

Iso9660FileSystem fs = Iso9660FileSystem.Read(image);
Console.WriteLine($"{fs.Volume.VolumeIdentifier}: {fs.Files.Count()} files");
foreach (IsoEntry entry in fs.Entries)
{
    Console.WriteLine($"{entry.Path} lba={entry.Lba} size={entry.Size} xa={entry.Xa?.Attributes:x4}");
}
```

Read a file as user data (exactly `Size` bytes, 2048 per sector):

```csharp
IsoEntry movie = fs.Find("MOVIE/MOVIE.MOV") ?? throw new FileNotFoundException("MOVIE/MOVIE.MOV");
using Stream file = fs.OpenUserData(movie);
byte[] movieBytes = new byte[movie.Size];
file.ReadExactly(movieBytes);
```

Read a file with Form 2 sectors as raw sectors, and enumerate its sectors:

```csharp
IsoEntry sound = fs.Find("SOUND.XA") ?? throw new FileNotFoundException("SOUND.XA");
using Stream raw = fs.OpenRawSectors(sound);
byte[] buffer = new byte[SectorSizes.Raw];
int form2Count = 0;
int form2Bytes = 0;
foreach (IsoFileSector sector in fs.EnumerateSectors(sound))
{
    raw.ReadExactly(buffer);
    if (sector.Info.Kind == SectorKind.Mode2Form2)
    {
        ReadOnlySpan<byte> payload = buffer.AsSpan(SectorSizes.Mode2DataOffset, SectorSizes.Form2UserData);
        form2Count++;
        form2Bytes += payload.Length;
    }
}
```

Read the user data of one sector, whatever the track or file, and check the EDC and ECC of a raw sector:

```csharp
byte[] userData = new byte[DiscImage.MaxUserDataLength];
UserDataRead read = image.ReadUserData(fs.ImageLba(sound.Lba), userData);
Console.WriteLine($"{read.Status}: {read.Length} bytes, kind {read.Kind}");

byte[] rawSector = new byte[SectorSizes.Raw];
if (image.ReadRawSector(fs.ImageLba(sound.Lba), rawSector))
{
    SectorCheck check = EdcEcc.Check(rawSector);
    Console.WriteLine($"EDC {check.Edc}, ECC {check.Ecc}");
}
```

## Per-sector rules

- Sectors are addressed by LBA counted from the start of the first file of the disc, the 150-sector lead-in not
  included: LBA 16 is the primary volume descriptor, and the absolute MSF of a header is LBA + 150.
- `DiscImage.ReadUserData` window: a cooked sector is returned whole (2048 bytes); raw Mode 1 gives 2048 bytes at
  offset 16; raw Mode 2 Form 1 gives 2048 bytes at offset 24; raw Mode 2 Form 2 gives 2324 bytes at offset 24. The
  destination must hold at least `DiscImage.MaxUserDataLength` (2324) bytes.
- `ReadUserData` does not throw for a sector it cannot interpret: `Status` says why and nothing is copied
  (`NotStored`, `AudioTrack`, `NoSync`, `FormUndetermined`, `UnknownMode`). It throws `ArgumentOutOfRangeException`
  for an LBA outside the disc, `ArgumentException` for a short destination and `DiscImageFormatException` when the
  file ends inside the sector.
- `Iso9660FileSystem.OpenUserData` gives 2048 bytes per sector, cut to `Size`, for Mode 1 (offset 16) and Mode 2 of any
  form (offset 24). A Form 2 sector therefore gives its first 2048 payload bytes only, as a 2048-byte extraction does.
  A sector without sync, of an unknown mode, in an audio track or not stored raises `IOException` naming the LBA when
  read; zeros are never made up.
- `OpenRawSectors` and `EnumerateSectors` give the file's `ceil(Size / 2048)` sectors as stored (2352 bytes each, so the
  full Form 2 payload of 2324 bytes is at offset 24). They throw `NotSupportedException` on an image stored in
  2048-byte sectors.
- The streams and the enumeration do not own the `DiscImage`, which must outlive them, and are not thread-safe.
- `RawSector.Classify` flags a header MSF different from LBA + 150 (`HeaderMsfMismatch`) without reclassifying the
  sector.
- `EdcEcc.Check`: Mode 2 Form 1 gets an EDC and an ECC verdict; Mode 2 Form 2 gets an EDC verdict (`Absent` when the
  stored EDC is zero, which is not an error) and ECC `NotApplicable`; every other kind is `NotChecked`.

## Limits and refusals

- The ISO 9660 file system is read on the first data track only, and only when that track starts at LBA 0
  (`Iso9660Exception` otherwise).
- Multi-extent entries (flag `0x80`), extended attribute records and a logical block size other than 2048 raise
  `Iso9660Exception`. Joliet and Rock Ridge are not read.
- `FILE` types other than BINARY (WAVE, MP3, OGG, OPUS, FLAC) are parsed but `DiscImage.Open` throws
  `DiscImageFormatException`; MOTOROLA, AIFF, `MODE2/2336`, `CDI/*` and `CDG` are cue parse errors.
- The EDC/ECC of Mode 1 sectors is not checked (`NotChecked`): no image to prove the Mode 1 calculation was available
  (plan P9). Reading Mode 1 tracks is supported.
- A pregap given by a `PREGAP` command is not stored in any file: its sectors have LBAs but `IsStored` is false,
  `ReadRawSector` returns false and `ReadUserData` returns `NotStored`. A pregap given by `INDEX 00` is stored. Postgap
  sectors have no LBA.
- A `FILE` that mixes tracks of different stored sector sizes (`MODE1/2048` with 2352-byte tracks) is refused.
- A `.cue` file is read with `File.ReadAllText`: a BOM is honoured, text without one is UTF-8, so file names in another
  code page may not match the file on disk.
- cueparser defect not reproduced (author's decision of 2026-11-07, open point O3 of the plan): in cueparser a `REM`
  alone on a line ended by a bare LF swallows the next line; here the next line is always parsed.
- Out of scope: CHD, ECM, PBP, CCD/IMG/SUB, MDS/MDF, cdrdao TOC, multisession, writing or modifying an image, ECC
  correction, decoding of audio, XA ADPCM and STR movies. There is no NuGet package.

## Tests

From the repository root:

```text
dotnet build PsxDiscImage.Tests/PsxDiscImage.Tests.csproj
dotnet test PsxDiscImage.Tests/PsxDiscImage.Tests.csproj --filter "Category!=RealDisc" --blame-hang-timeout 5m
```

The unit tests use a synthetic PS1 disc written by `PsxDiscImage.Tests/Fixtures/SyntheticDiscBuilder.cs` (cross-checked
by independent Python scripts in `ai-agent/tasks/psx-disc-image/`) and the 55-sheet cueparser corpus in
`PsxDiscImage.Tests/TestData/cueparser-corpus/`. No disc content is stored in the repository, only measured facts.

The `RealDisc` tests (trait `Category=RealDisc`) compare the library with facts measured on real images by an
independent Python oracle (`PsxDiscImage.Tests/TestData/real-discs.json`). They need the images on the machine: set
`PSXDISCIMAGE_REALDISC_PATHS` to the absolute path of a JSON file mapping image identifiers to paths (a model with this
machine's paths is `PsxDiscImage.Tests/TestData/real-disc-paths.example.json`), then run:

```text
dotnet test PsxDiscImage.Tests/PsxDiscImage.Tests.csproj --filter "Category=RealDisc" --blame-hang-timeout 10m
```

Without the variable, or with a missing identifier or path, these tests fail and name what is missing; they are never
skipped silently. To regenerate the oracle (Python 3, standard library only), see
`ai-agent/tasks/psx-disc-image/oracle-run.md`; the full run is:

```text
python -I ai-agent/tasks/psx-disc-image/oracle_real_discs.py --paths PsxDiscImage.Tests/TestData/real-disc-paths.example.json --out PsxDiscImage.Tests/TestData/real-discs.json
```

## Licence and third-party code

The repository is MIT. `PsxDiscImage` adapts MIT code from two components of pcsx-redux, iec-60908b (EDC/ECC) and
cueparser (cue grammar and disc layout, plus its test corpus); their notices are in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Code under GPL or other copyleft or non-commercial licences was
read to understand behaviour and was never copied.
