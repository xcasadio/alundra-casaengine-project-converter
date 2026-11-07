using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;
using PsxDiscImage.Sectors;
using PsxDiscImage.Tests.Fixtures;
using Xunit;

namespace PsxDiscImage.Tests.Iso9660;

public class FileStreamTests
{
    // Opens the disc (raw .bin or cooked .iso, optionally with its image bytes altered) and runs `body`.
    private static void With(
        SyntheticDisc disc, bool raw, Action<Iso9660FileSystem, DiscImage> body, Action<byte[]>? corrupt = null)
    {
        using var folder = new TempFolder();
        byte[] bytes = raw ? disc.RawImage() : disc.CookedImage();
        corrupt?.Invoke(bytes);
        string path = folder.Write(raw ? "disc.bin" : "disc.iso", bytes);
        using DiscImage image = DiscImage.Open(path);
        body(Iso9660FileSystem.Read(image), image);
    }

    // The model's user data: the first 2048 data bytes of each sector, cut to the ISO size.
    private static byte[] ExpectedUserData(SyntheticDisc disc, SyntheticEntry entry)
    {
        var bytes = new byte[entry.IsoSize];
        for (int i = 0; i < entry.SectorCount; i++)
        {
            int n = Math.Min(SectorSizes.UserData, entry.IsoSize - i * SectorSizes.UserData);
            disc.Sectors[entry.Lba + i].Payload.AsSpan(0, n).CopyTo(bytes.AsSpan(i * SectorSizes.UserData));
        }

        return bytes;
    }

    private static byte[] ReadAll(Stream stream)
    {
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private static IEnumerable<SyntheticEntry> Files(SyntheticDisc disc) => disc.Entries.Where(e => !e.IsDirectory);

    // ---------------------------------------------------------------- user-data stream

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Every_File_Equals_The_Model_User_Data(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw, (fs, _) =>
        {
            int checkedFiles = 0;
            foreach (SyntheticEntry e in Files(disc))
            {
                using Stream stream = fs.OpenUserData(fs.Find(e.Path)!);
                Assert.Equal(e.IsoSize, stream.Length);
                Assert.Equal(ExpectedUserData(disc, e), ReadAll(stream));
                checkedFiles++;
            }

            // 80 small files + DEEP.BIN + ODD.BIN + SYSTEM.CNF + SOUND.XA + MOVIE.MOV.
            Assert.Equal(SyntheticDiscBuilder.DataFileCount + 5, checkedFiles);
        });
    }

    [Fact]
    public void A_File_Of_Size_Not_A_Multiple_Of_2048_Is_Cut_To_Its_Size()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: true, (fs, _) =>
        {
            using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
            Assert.Equal(5000, stream.Length);
            byte[] all = ReadAll(stream);
            Assert.Equal(5000, all.Length);
            Assert.Equal(0, stream.Read(new byte[10], 0, 10));
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Interleaved_Files_Give_The_Same_2048_Byte_Window_On_The_Raw_And_The_Cooked_Image(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw, (fs, _) =>
        {
            foreach (string path in new[] { "/SOUND.XA", "/MOVIE/MOVIE.MOV" })
            {
                SyntheticEntry e = disc.Entry(path);
                Assert.True(e.Form2Sectors > 0);
                using Stream stream = fs.OpenUserData(fs.Find(path)!);
                Assert.Equal(e.SectorCount * SectorSizes.UserData, stream.Length);
                Assert.Equal(ExpectedUserData(disc, e), ReadAll(stream));
            }
        });
    }

    [Fact]
    public void Partial_Reads_Within_And_Across_Sector_Boundaries_Equal_The_Model()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        SyntheticEntry e = disc.Entry("/SOUND.XA");
        byte[] expected = ExpectedUserData(disc, e);
        (long Start, int Count)[] cases =
        [
            (0, 1), (0, 2048), (2047, 1), (2047, 2), (2048, 1), (2048, 2048), (2040, 20), (100, 5000), (4095, 3), (expected.Length - 5, 5),
        ];
        foreach (bool raw in new[] { true, false })
        {
            With(disc, raw, (fs, _) =>
            {
                using Stream stream = fs.OpenUserData(fs.Find("/SOUND.XA")!);
                foreach ((long start, int count) in cases)
                {
                    stream.Position = start;
                    var buffer = new byte[count];
                    int read = 0;
                    while (read < count)
                    {
                        int n = stream.Read(buffer, read, count - read);
                        Assert.True(n > 0);
                        read += n;
                    }

                    Assert.Equal(expected.AsSpan((int)start, count).ToArray(), buffer);
                    Assert.Equal(start + count, stream.Position);
                }
            });
        }
    }

    [Fact]
    public void Seek_From_Begin_Current_And_End_Then_Read()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        byte[] expected = ExpectedUserData(disc, disc.Entry("/ODD.BIN"));
        With(disc, raw: true, (fs, _) =>
        {
            using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
            Assert.True(stream.CanRead && stream.CanSeek && !stream.CanWrite);

            Assert.Equal(3000, stream.Seek(3000, SeekOrigin.Begin));
            Assert.Equal(expected[3000], (byte)stream.ReadByte());

            Assert.Equal(3001 - 2000, stream.Seek(-2000, SeekOrigin.Current));
            var buffer = new byte[10];
            Assert.Equal(10, stream.Read(buffer, 0, 10));
            Assert.Equal(expected.AsSpan(1001, 10).ToArray(), buffer);

            Assert.Equal(4990, stream.Seek(-10, SeekOrigin.End));
            Assert.Equal(10, stream.Read(buffer, 0, 10));
            Assert.Equal(expected.AsSpan(4990, 10).ToArray(), buffer);

            Assert.Equal(0, stream.Seek(0, SeekOrigin.Begin));
            Assert.Equal(expected[0], (byte)stream.ReadByte());
        });
    }

    [Fact]
    public void Reads_At_Or_Past_The_End_Return_0_And_A_Negative_Seek_Is_Refused()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: true, (fs, _) =>
        {
            using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
            var buffer = new byte[16];
            stream.Position = 5000;
            Assert.Equal(0, stream.Read(buffer, 0, 16));
            stream.Position = 9000;
            Assert.Equal(0, stream.Read(buffer, 0, 16));
            Assert.Equal(-1, stream.ReadByte());

            stream.Position = 4995;
            Assert.Equal(5, stream.Read(buffer, 0, 16));

            Assert.Throws<IOException>(() => stream.Seek(-1, SeekOrigin.Begin));
            Assert.Throws<IOException>(() => stream.Seek(-5001, SeekOrigin.End));
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Position = -1);
            Assert.Throws<NotSupportedException>(() => stream.Write(buffer, 0, 1));
            Assert.Throws<NotSupportedException>(() => stream.SetLength(1));
        });
    }

    [Fact]
    public void A_Directory_Is_Refused()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: true, (fs, _) =>
        {
            Assert.Throws<ArgumentException>(() => fs.OpenUserData(fs.Find("/DATA")!));
            Assert.Throws<ArgumentException>(() => fs.OpenRawSectors(fs.Find("/DATA")!));
            Assert.Throws<ArgumentException>(() => fs.EnumerateSectors(fs.Find("/DATA")!));
            Assert.Throws<ArgumentNullException>(() => fs.OpenUserData(null!));
        });
    }

    // ---------------------------------------------------------------- explicit errors

    [Fact]
    public void A_File_Whose_Extent_Covers_A_No_Sync_Sector_Is_An_IOException_Naming_The_Lba()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        SyntheticEntry e = disc.Entry("/ODD.BIN");
        int bad = e.Lba + 1;
        With(
            disc,
            raw: true,
            (fs, _) =>
            {
                using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
                var buffer = new byte[SectorSizes.UserData];
                Assert.Equal(SectorSizes.UserData, stream.Read(buffer, 0, buffer.Length));
                var ex = Assert.Throws<IOException>(() => stream.Read(buffer, 0, buffer.Length));
                Assert.Contains($"LBA {bad}", ex.Message);
                Assert.Contains("sync", ex.Message);
            },
            raw => raw[bad * SectorSizes.Raw + 5] = 0x00);
    }

    [Fact]
    public void A_Sector_Of_Unknown_Mode_Is_An_IOException()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        int bad = disc.Entry("/ODD.BIN").Lba;
        With(
            disc,
            raw: true,
            (fs, _) =>
            {
                using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
                var ex = Assert.Throws<IOException>(() => stream.ReadByte());
                Assert.Contains($"LBA {bad}", ex.Message);
                Assert.Contains("mode", ex.Message);
            },
            raw => raw[bad * SectorSizes.Raw + SectorSizes.HeaderModeOffset] = 7);
    }

    [Fact]
    public void A_Mode_2_Sector_Of_Undetermined_Form_Gives_Its_Bytes_24_To_2071()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        SyntheticEntry e = disc.Entry("/ODD.BIN");
        With(
            disc,
            raw: true,
            (fs, _) =>
            {
                using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
                Assert.Equal(ExpectedUserData(disc, e), ReadAll(stream));
                Assert.Equal(
                    SectorKind.Mode2FormUndetermined,
                    fs.EnumerateSectors(fs.Find("/ODD.BIN")!).First().Info.Kind);
            },
            raw => raw[e.Lba * SectorSizes.Raw + SectorSizes.SubHeaderCopyOffset + 2] ^= 0x20);
    }

    [Fact]
    public void A_Mode_1_Sector_Gives_Its_Bytes_16_To_2063()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        SyntheticEntry e = disc.Entry("/ODD.BIN");
        byte[]? mode1Data = null;
        With(
            disc,
            raw: true,
            (fs, _) =>
            {
                using Stream stream = fs.OpenUserData(fs.Find("/ODD.BIN")!);
                var buffer = new byte[SectorSizes.UserData];
                Assert.Equal(SectorSizes.UserData, stream.Read(buffer, 0, buffer.Length));
                Assert.Equal(mode1Data, buffer);
            },
            raw =>
            {
                // Rewrite the first sector as Mode 1: mode byte 1, user data from offset 16.
                int start = e.Lba * SectorSizes.Raw;
                raw[start + SectorSizes.HeaderModeOffset] = 1;
                mode1Data = new byte[SectorSizes.UserData];
                for (int i = 0; i < mode1Data.Length; i++)
                {
                    mode1Data[i] = (byte)(i * 7 + 3);
                }

                mode1Data.CopyTo(raw, start + SectorSizes.Mode1DataOffset);
            });
    }

    [Fact]
    public void A_Sector_Beyond_The_Disc_Is_An_IOException()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: true, (fs, image) =>
        {
            var beyond = new IsoEntry("/X.BIN", "X.BIN", 1, image.TotalSectors - 1, 4096, false, null);
            using Stream stream = fs.OpenUserData(beyond);
            stream.Position = 2048;
            var ex = Assert.Throws<IOException>(() => stream.ReadByte());
            Assert.Contains($"LBA {image.TotalSectors}", ex.Message);
        });
    }

    // ---------------------------------------------------------------- raw-sector stream

    [Fact]
    public void The_Raw_Stream_Of_A_File_Is_2352_Bytes_Per_Sector_And_Equals_The_Image_Bytes()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        byte[] rawImage = disc.RawImage();
        With(disc, raw: true, (fs, _) =>
        {
            foreach (string path in new[] { "/ODD.BIN", "/SOUND.XA", "/MOVIE/MOVIE.MOV", "/SYSTEM.CNF" })
            {
                SyntheticEntry e = disc.Entry(path);
                using Stream stream = fs.OpenRawSectors(fs.Find(path)!);
                Assert.Equal((long)e.SectorCount * SectorSizes.Raw, stream.Length);
                Assert.Equal(
                    rawImage.AsSpan(e.Lba * SectorSizes.Raw, e.SectorCount * SectorSizes.Raw).ToArray(),
                    ReadAll(stream));
            }
        });
    }

    [Fact]
    public void The_Raw_Stream_Of_A_Form_2_File_Carries_The_Full_2324_Byte_Payload_Of_Its_Form_2_Sectors()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: true, (fs, _) =>
        {
            foreach (string path in new[] { "/SOUND.XA", "/MOVIE/MOVIE.MOV" })
            {
                SyntheticEntry e = disc.Entry(path);
                using Stream stream = fs.OpenRawSectors(fs.Find(path)!);
                var sector = new byte[SectorSizes.Raw];
                int form2 = 0;
                for (int i = 0; i < e.SectorCount; i++)
                {
                    stream.Position = (long)i * SectorSizes.Raw;
                    stream.ReadExactly(sector);
                    SyntheticSector model = disc.Sectors[e.Lba + i];
                    if (model.Form2)
                    {
                        form2++;
                        Assert.Equal(SectorSizes.Form2UserData, model.Payload.Length);
                        Assert.Equal(
                            model.Payload,
                            sector.AsSpan(SectorSizes.Mode2DataOffset, SectorSizes.Form2UserData).ToArray());
                        Assert.Equal(model.Submode, sector[SectorSizes.SubHeaderOffset + 2]);
                    }
                    else
                    {
                        Assert.Equal(
                            model.Payload,
                            sector.AsSpan(SectorSizes.Mode2DataOffset, SectorSizes.UserData).ToArray());
                    }
                }

                Assert.Equal(e.Form2Sectors, form2);
            }
        });
    }

    [Fact]
    public void The_Raw_Stream_Is_Not_Available_On_A_Cooked_Image()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: false, (fs, _) =>
        {
            NotSupportedException ex = Assert.Throws<NotSupportedException>(() => fs.OpenRawSectors(fs.Find("/ODD.BIN")!));
            Assert.Contains("raw", ex.Message);
            Assert.Throws<NotSupportedException>(() => fs.EnumerateSectors(fs.Find("/ODD.BIN")!));
        });
    }

    // ---------------------------------------------------------------- per-sector enumeration

    [Fact]
    public void Enumeration_Reports_Each_Sector_Lba_Kind_And_Subheader()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        With(disc, raw: true, (fs, _) =>
        {
            foreach (string path in new[] { "/SOUND.XA", "/MOVIE/MOVIE.MOV", "/ODD.BIN" })
            {
                SyntheticEntry e = disc.Entry(path);
                IsoFileSector[] sectors = fs.EnumerateSectors(fs.Find(path)!).ToArray();
                Assert.Equal(e.SectorCount, sectors.Length);
                for (int i = 0; i < sectors.Length; i++)
                {
                    SyntheticSector model = disc.Sectors[e.Lba + i];
                    Assert.Equal(i, sectors[i].Index);
                    Assert.Equal(e.Lba + i, sectors[i].ImageLba);
                    Assert.Equal(model.Form2 ? SectorKind.Mode2Form2 : SectorKind.Mode2Form1, sectors[i].Info.Kind);
                    Assert.Equal(model.FileNumber, sectors[i].Info.SubHeader.FileNumber);
                    Assert.Equal(model.Channel, sectors[i].Info.SubHeader.Channel);
                    Assert.Equal((byte)model.Submode, (byte)sectors[i].Info.SubHeader.Submode);
                    Assert.Equal(model.Coding, sectors[i].Info.SubHeader.CodingInfo);
                }

                Assert.Equal(e.Form2Sectors, sectors.Count(s => s.Info.Kind == SectorKind.Mode2Form2));
            }
        });
    }
}
