using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;
using PsxDiscImage.Sectors;
using PsxDiscImage.Tests.Fixtures;
using Xunit;

namespace PsxDiscImage.Tests;

/// <summary>
/// Runs the code examples of PsxDiscImage/README.md against the synthetic disc. The snippets below are copied verbatim
/// from the README (same order, same scope); a renamed API breaks this build.
/// </summary>
public class ReadmeExamplesTests
{
    [Fact]
    public void The_README_Snippets_Compile_And_Run_On_The_Synthetic_Raw_Disc()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        using var folder = new TempFolder();
        string path = folder.Write("disc.bin", disc.RawImage());

        // ---- README: "Open an image and read the ISO 9660 tree"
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

        // ---- README: "Read a file as user data"
        IsoEntry movie = fs.Find("MOVIE/MOVIE.MOV") ?? throw new FileNotFoundException("MOVIE/MOVIE.MOV");
        using Stream file = fs.OpenUserData(movie);
        byte[] movieBytes = new byte[movie.Size];
        file.ReadExactly(movieBytes);

        // ---- README: "Read a file with Form 2 sectors as raw sectors, and enumerate its sectors"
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

        // ---- README: "Read the user data of one sector ... and check the EDC and ECC of a raw sector"
        byte[] userData = new byte[DiscImage.MaxUserDataLength];
        UserDataRead read = image.ReadUserData(fs.ImageLba(sound.Lba), userData);
        Console.WriteLine($"{read.Status}: {read.Length} bytes, kind {read.Kind}");

        byte[] rawSector = new byte[SectorSizes.Raw];
        if (image.ReadRawSector(fs.ImageLba(sound.Lba), rawSector))
        {
            SectorCheck check = EdcEcc.Check(rawSector);
            Console.WriteLine($"EDC {check.Edc}, ECC {check.Ecc}");
        }

        // ---- Results the README snippets must produce on this disc.
        SyntheticEntry soundModel = disc.Entry("/SOUND.XA");
        SyntheticEntry movieModel = disc.Entry("/MOVIE/MOVIE.MOV");
        Assert.Equal(DiscImageFormat.RawBin, image.Format);
        Assert.Single(image.Tracks);
        Assert.Equal(movieModel.IsoSize, movieBytes.Length);
        Assert.Equal(soundModel.Form2Sectors, form2Count);
        Assert.Equal(soundModel.Form2Sectors * SectorSizes.Form2UserData, form2Bytes);
        Assert.Equal(DataSectorStatus.Ok, read.Status);
        SyntheticSector firstSound = disc.Sectors[soundModel.Lba];
        Assert.Equal(firstSound.Payload.Length, read.Length);
        Assert.Equal(firstSound.Payload, userData.AsSpan(0, read.Length).ToArray());
        Assert.True(image.ReadRawSector(fs.ImageLba(sound.Lba), rawSector));
        SectorCheck soundCheck = EdcEcc.Check(rawSector);
        Assert.Equal(EdcResult.Good, soundCheck.Edc);
        Assert.Equal(firstSound.Form2 ? EccResult.NotApplicable : EccResult.Good, soundCheck.Ecc);
    }
}
