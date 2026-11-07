using System.Text;
using PsxDiscImage.Images;
using PsxDiscImage.Iso9660;
using PsxDiscImage.Tests.Fixtures;
using Xunit;

namespace PsxDiscImage.Tests.Iso9660;

public class Iso9660FileSystemTests
{
    private static Iso9660FileSystem Read(SyntheticDisc disc, bool raw, out TempFolder folder, out DiscImage image)
    {
        folder = new TempFolder();
        string path = raw
            ? folder.Write("disc.bin", disc.RawImage())
            : folder.Write("disc.iso", disc.CookedImage());
        image = DiscImage.Open(path);
        return Iso9660FileSystem.Read(image);
    }

    private static T WithFileSystem<T>(SyntheticDisc disc, bool raw, Func<Iso9660FileSystem, T> body)
    {
        Iso9660FileSystem fs = Read(disc, raw, out TempFolder folder, out DiscImage image);
        using (folder)
        using (image)
        {
            return body(fs);
        }
    }

    private static Iso9660Exception ReadFails(SyntheticDisc disc, bool raw)
    {
        using var folder = new TempFolder();
        string path = raw
            ? folder.Write("disc.bin", disc.RawImage())
            : folder.Write("disc.iso", disc.CookedImage());
        using DiscImage image = DiscImage.Open(path);
        return Assert.Throws<Iso9660Exception>(() => Iso9660FileSystem.Read(image));
    }

    // Finds the directory record whose identifier starts with `name` in the extent of directory `dirPath`.
    private static (byte[] Page, int Offset) FindRecord(SyntheticDisc disc, string dirPath, string name)
    {
        SyntheticEntry dir = disc.Entries.Single(e => e.Path == dirPath);
        for (int i = 0; i < dir.SectorCount; i++)
        {
            byte[] page = disc.Sectors[dir.Lba + i].Payload;
            int offset = 0;
            while (offset < page.Length && page[offset] != 0)
            {
                int idLength = page[offset + 32];
                if (idLength > 1 && Encoding.ASCII.GetString(page, offset + 33, idLength).StartsWith(name, StringComparison.Ordinal))
                {
                    return (page, offset);
                }

                offset += page[offset];
            }
        }

        throw new InvalidOperationException($"record {name} not found in {dirPath}");
    }

    // ---------------------------------------------------------------- the whole tree

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void File_Table_Equals_The_Generated_Entries(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, raw, fs =>
        {
            SyntheticEntry[] expected = disc.Entries.Where(e => e.Path != "/").ToArray();
            Assert.Equal(expected.Length, fs.Entries.Count);
            foreach (SyntheticEntry e in expected)
            {
                IsoEntry? actual = fs.Find(e.Path);
                Assert.True(actual is not null, e.Path);
                Assert.Equal(e.Path, actual!.Path);
                Assert.Equal(e.Lba, actual.Lba);
                Assert.Equal(e.IsoSize, actual.Size);
                Assert.Equal(e.IsDirectory, actual.IsDirectory);
                Assert.Equal(e.SectorCount, actual.SectorCount);
                Assert.True(actual.HasXa, e.Path);
                Assert.Equal(e.XaAttributes, actual.Xa!.Value.Attributes);
                Assert.Equal(e.XaFileNumber, actual.Xa.Value.FileNumber);
                Assert.Equal(e.Lba, fs.ImageLba(actual.Lba));
            }

            Assert.Equal(expected.Count(e => !e.IsDirectory), fs.Files.Count());
            return 0;
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Root_And_Volume_Descriptor(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, raw, fs =>
        {
            Assert.Equal(SyntheticDisc.PrimaryVolumeDescriptorLba, fs.Volume.Lba);
            Assert.Equal("PLAYSTATION", fs.Volume.SystemIdentifier);
            Assert.Equal("SYNTHETIC", fs.Volume.VolumeIdentifier);
            Assert.Equal(disc.SectorCount, fs.Volume.VolumeSpaceSize);
            Assert.Equal(2048, fs.Volume.LogicalBlockSize);
            Assert.True(fs.Volume.HasXaMarker);
            Assert.Equal(disc.RootLba, fs.Root.Lba);
            Assert.True(fs.Root.IsDirectory);
            Assert.Equal("/", fs.Root.Path);
            Assert.False(fs.Root.HasXa);
            Assert.Equal(0, fs.TrackStartLba);
            return 0;
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Data_Directory_Spans_Three_Sectors_And_Lists_80_Files(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, raw, fs =>
        {
            IsoEntry data = fs.Find("/DATA")!;
            Assert.Equal(3, data.SectorCount);
            IsoEntry[] files = fs.Entries.Where(e => !e.IsDirectory && e.Path.StartsWith("/DATA/N", StringComparison.Ordinal)).ToArray();
            Assert.Equal(SyntheticDiscBuilder.DataFileCount, files.Length);
            Assert.Equal("N000.DAT", files[0].Name);
            Assert.Equal(1, files[0].Version);
            Assert.Equal("/DATA/N079.DAT", files[^1].Path);
            Assert.NotNull(fs.Find("/DATA/SUB/DEEP.BIN"));
            return 0;
        });
    }

    [Theory]
    [InlineData("/DATA/N079.DAT")]
    [InlineData("\\DATA\\N079.DAT")]
    [InlineData("data/n079.dat")]
    [InlineData("/Data\\Sub/deep.BIN")]
    [InlineData("/data/")]
    [InlineData("\\")]
    public void Lookup_Accepts_Both_Separators_And_Any_Case(string path)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, true, fs =>
        {
            Assert.NotNull(fs.Find(path));
            return 0;
        });
    }

    [Theory]
    [InlineData("/DATA/N080.DAT")]
    [InlineData("/DATA/N079.DAT;1")]
    [InlineData("/NOPE")]
    public void Lookup_Of_A_Missing_Path_Is_Null(string path)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, true, fs =>
        {
            Assert.Null(fs.Find(path));
            return 0;
        });
    }

    [Fact]
    public void Lookup_Returns_The_Same_Entry_For_Any_Spelling()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, true, fs =>
        {
            Assert.Same(fs.Find("/SOUND.XA"), fs.Find("\\sound.xa"));
            Assert.Same(fs.Root, fs.Find("/"));
            return 0;
        });
    }

    // ---------------------------------------------------------------- XA

    [Fact]
    public void Xa_Attribute_Helpers_Follow_The_Bits()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        WithFileSystem(disc, true, fs =>
        {
            XaRecord plain = fs.Find("/SYSTEM.CNF")!.Xa!.Value;
            Assert.True(plain.IsForm1);
            Assert.False(plain.IsForm2 || plain.IsInterleaved || plain.IsCdda || plain.IsDirectory);

            XaRecord sound = fs.Find("/SOUND.XA")!.Xa!.Value;
            Assert.True(sound.IsForm2);
            Assert.False(sound.IsForm1 || sound.IsInterleaved || sound.IsCdda || sound.IsDirectory);

            XaRecord movie = fs.Find("/MOVIE/MOVIE.MOV")!.Xa!.Value;
            Assert.True(movie.IsForm1 && movie.IsForm2 && movie.IsInterleaved);
            Assert.False(movie.IsCdda || movie.IsDirectory);
            Assert.Equal(2, movie.FileNumber);

            Assert.True(fs.Find("/DATA")!.Xa!.Value.IsDirectory);
            return 0;
        });

        Assert.True(new XaRecord(0, 0, 0x4000, 0).IsCdda);
        Assert.False(new XaRecord(0, 0, 0xBFFF, 0).IsCdda);
    }

    [Fact]
    public void Xa_Group_And_User_Ids_Are_Big_Endian()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "ODD.BIN");
        Assert.Equal(9, page[offset + 32]); // "ODD.BIN;1" is 9 bytes (odd): no padding byte
        int xa = offset + 33 + 9;
        page[xa] = 0x12;
        page[xa + 1] = 0x34;
        page[xa + 2] = 0x56;
        page[xa + 3] = 0x78;
        WithFileSystem(disc, true, fs =>
        {
            XaRecord record = fs.Find("/ODD.BIN")!.Xa!.Value;
            Assert.Equal(0x1234, record.GroupId);
            Assert.Equal(0x5678, record.UserId);
            return 0;
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Record_Without_The_XA_Signature_Has_No_Xa(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "ODD.BIN");
        int signature = offset + 33 + 9 + 6; // identifier of 9 bytes, then 6 bytes of ids and attributes
        Assert.Equal((byte)'X', page[signature]);
        page[signature] = 0;
        WithFileSystem(disc, raw, fs =>
        {
            IsoEntry odd = fs.Find("/ODD.BIN")!;
            Assert.False(odd.HasXa);
            Assert.Null(odd.Xa);
            Assert.Equal(5000, odd.Size);
            Assert.True(fs.Find("/SYSTEM.CNF")!.HasXa);
            return 0;
        });
    }

    [Fact]
    public void A_Record_Too_Short_For_An_Xa_Record_Has_No_Xa()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "ODD.BIN");
        // Cut the system use area to 13 bytes: the XA record no longer fits. The next record then starts 1 byte early,
        // so the rest of the directory is shifted: move it.
        int length = page[offset];
        byte[] tail = page.AsSpan(offset + length).ToArray();
        page[offset] = (byte)(length - 1);
        Array.Clear(page, offset + length - 1, page.Length - offset - length + 1);
        tail.CopyTo(page.AsSpan(offset + length - 1));
        WithFileSystem(disc, true, fs =>
        {
            Assert.False(fs.Find("/ODD.BIN")!.HasXa);
            Assert.True(fs.Find("/SOUND.XA")!.HasXa);
            return 0;
        });
    }

    [Fact]
    public void Xa_Of_An_Even_Length_Identifier_Starts_After_A_Padding_Byte()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        // "SOUND.XA;1" is 10 bytes: the builder pads it, and the XA record is read at 33 + 10 + 1.
        (byte[] page, int offset) = FindRecord(disc, "/", "SOUND.XA");
        Assert.Equal(10, page[offset + 32]);
        Assert.Equal(33 + 10 + 1 + 14, page[offset]);
        WithFileSystem(disc, true, fs =>
        {
            Assert.Equal(SyntheticDisc.XaFileAttributes, fs.Find("/SOUND.XA")!.Xa!.Value.Attributes);
            return 0;
        });
    }

    // ---------------------------------------------------------------- explicit errors

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Directory_Record_Pointing_Back_To_An_Ancestor_Is_A_Loop_Error(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/DATA/SUB", "DEEP.BIN");
        page[offset + 25] |= 0x02; // now a directory...
        BitConverter.TryWriteBytes(page.AsSpan(offset + 2, 4), disc.RootLba); // ...whose extent is the root
        Iso9660Exception error = ReadFails(disc, raw);
        Assert.Contains("already visited", error.Message);
    }

    [Fact]
    public void A_Directory_Pointing_To_Itself_Is_A_Loop_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        SyntheticEntry sub = disc.Entry("/DATA/SUB");
        (byte[] page, int offset) = FindRecord(disc, "/DATA/SUB", "DEEP.BIN");
        page[offset + 25] |= 0x02;
        BitConverter.TryWriteBytes(page.AsSpan(offset + 2, 4), sub.Lba);
        Assert.Contains("already visited", ReadFails(disc, true).Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Multi_Extent_Entry_Is_An_Explicit_Error(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "ODD.BIN");
        page[offset + 25] |= 0x80;
        Iso9660Exception error = ReadFails(disc, raw);
        Assert.Contains("multi-extent", error.Message);
        Assert.Contains("/ODD.BIN", error.Message);
    }

    // Raw only: DiscImage.Open recognises a cooked image by its "CD001", so it would refuse this one before the reader runs.
    [Fact]
    public void A_Bad_Primary_Volume_Descriptor_Is_An_Explicit_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        disc.Sectors[SyntheticDisc.PrimaryVolumeDescriptorLba].Payload[1] = (byte)'X';
        Assert.Contains("CD001", ReadFails(disc, raw: true).Message);
    }

    [Fact]
    public void A_Descriptor_Set_Without_A_Primary_Volume_Descriptor_Is_An_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        disc.Sectors[SyntheticDisc.PrimaryVolumeDescriptorLba].Payload[0] = 2; // supplementary, not primary
        Assert.Contains("primary volume descriptor", ReadFails(disc, true).Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Missing_Terminator_Is_An_Explicit_Error(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        disc.Sectors[SyntheticDisc.TerminatorLba].Payload[0] = 2;
        Assert.Contains("terminator", ReadFails(disc, raw).Message);
    }

    [Fact]
    public void A_Descriptor_Set_Running_To_The_End_Of_The_Disc_Is_An_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        for (int lba = SyntheticDisc.TerminatorLba; lba < disc.SectorCount; lba++)
        {
            byte[] payload = disc.Sectors[lba].Payload;
            payload[0] = 2;
            "CD001"u8.CopyTo(payload.AsSpan(1));
        }

        Assert.Contains("terminator", ReadFails(disc, true).Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Logical_Block_Size_Other_Than_2048_Is_An_Explicit_Error(bool raw)
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        byte[] pvd = disc.Sectors[SyntheticDisc.PrimaryVolumeDescriptorLba].Payload;
        pvd[128] = 0x00; // 512 little-endian...
        pvd[129] = 0x02;
        pvd[130] = 0x02; // ...and big-endian
        pvd[131] = 0x00;
        Iso9660Exception error = ReadFails(disc, raw);
        Assert.Contains("512", error.Message);
        Assert.Contains("logical block size", error.Message);
    }

    [Fact]
    public void A_Record_Shorter_Than_Its_Fixed_Part_Is_An_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "ODD.BIN");
        page[offset] = 10;
        Assert.Contains("length 10", ReadFails(disc, true).Message);
    }

    [Fact]
    public void A_Record_Overrunning_Its_Sector_Is_An_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        // The first page of /DATA is packed up to its last record, which sits within 100 bytes of the page end.
        byte[] page = disc.Sectors[disc.Entry("/DATA").Lba].Payload;
        int last = 0;
        for (int offset = 0; page[offset] != 0; offset += page[offset])
        {
            last = offset;
        }

        Assert.True(last > 1900, "the last record of the page starts near its end");
        page[last] = 200;
        Assert.Contains("overruns", ReadFails(disc, true).Message);
    }

    [Fact]
    public void An_Extended_Attribute_Record_Is_An_Explicit_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "ODD.BIN");
        page[offset + 1] = 1;
        Assert.Contains("extended attribute", ReadFails(disc, true).Message);
    }

    [Fact]
    public void A_Directory_Extent_Past_The_End_Of_The_Disc_Is_An_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        (byte[] page, int offset) = FindRecord(disc, "/", "MOVIE");
        BitConverter.TryWriteBytes(page.AsSpan(offset + 2, 4), disc.SectorCount + 10);
        Assert.Contains("outside the data track", ReadFails(disc, true).Message);
    }

    [Fact]
    public void An_Image_Without_A_Data_Track_Is_An_Error()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        using var folder = new TempFolder();
        folder.Write("disc.bin", disc.RawImage());
        string cue = folder.WriteText("disc.cue", "FILE \"disc.bin\" BINARY\r\n  TRACK 01 AUDIO\r\n    INDEX 01 00:00:00\r\n");
        using DiscImage image = DiscImage.Open(cue);
        Assert.Throws<Iso9660Exception>(() => Iso9660FileSystem.Read(image));
    }

    [Fact]
    public void A_Data_Track_That_Does_Not_Start_At_Lba_0_Is_Refused_Not_Guessed()
    {
        SyntheticDisc disc = SyntheticDiscBuilder.Build();
        using var folder = new TempFolder();
        folder.Write("disc.bin", disc.RawImage());
        // INDEX 00 at 0 and INDEX 01 at 10 frames: the data track starts at LBA 10.
        string cue = folder.WriteText(
            "disc.cue", "FILE \"disc.bin\" BINARY\r\n  TRACK 01 MODE2/2352\r\n    INDEX 00 00:00:00\r\n    INDEX 01 00:00:10\r\n");
        using DiscImage image = DiscImage.Open(cue);
        Assert.Equal(10, image.Tracks[0].StartLba);
        Iso9660Exception error = Assert.Throws<Iso9660Exception>(() => Iso9660FileSystem.Read(image));
        Assert.Contains("not 0", error.Message);
    }
}
