using System.Buffers.Binary;
using PsxDiscImage.Sectors;
using Xunit;

namespace PsxDiscImage.Tests.Fixtures;

/// <summary>
/// Shape tests of the synthetic disc builder. They parse the bytes with a few lines of their own and do not use any
/// reader code (the C# ISO 9660 reader is T4.2). The independent proof is the Python cross-check, see
/// ai-agent/tasks/psx-disc-image/builder-crosscheck.md; these tests also write the two images where the scripts read them.
/// </summary>
public class SyntheticDiscBuilderTests
{
    private static readonly SyntheticDisc Disc = SyntheticDiscBuilder.Build();

    private static ReadOnlySpan<byte> Raw(byte[] image, int lba) => image.AsSpan(lba * SectorSizes.Raw, SectorSizes.Raw);

    private static byte Bcd(int value) => (byte)(value / 10 * 16 + value % 10);

    [Fact]
    public void Images_Are_Written_To_The_Test_Output_Folder_For_The_Python_Cross_Check()
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "synthetic");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "synthetic-raw.bin"), Disc.RawImage());
        File.WriteAllBytes(Path.Combine(folder, "synthetic-cooked.iso"), Disc.CookedImage());

        Assert.Equal(Disc.SectorCount * SectorSizes.Raw, new FileInfo(Path.Combine(folder, "synthetic-raw.bin")).Length);
        Assert.Equal(Disc.SectorCount * SectorSizes.UserData, new FileInfo(Path.Combine(folder, "synthetic-cooked.iso")).Length);
    }

    [Fact]
    public void Build_Is_Deterministic()
    {
        Assert.Equal(Disc.RawImage(), SyntheticDiscBuilder.Build().RawImage());
    }

    [Fact]
    public void Every_Raw_Sector_Is_Mode2_With_Sync_Msf_Equal_Subheaders_And_Valid_Edc_Ecc()
    {
        byte[] image = Disc.RawImage();
        Assert.Equal(Disc.SectorCount * SectorSizes.Raw, image.Length);
        byte[] sync = [0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x00];
        for (int lba = 0; lba < Disc.SectorCount; lba++)
        {
            ReadOnlySpan<byte> sector = Raw(image, lba);
            Assert.True(sector[..12].SequenceEqual(sync), $"sync of sector {lba}");

            int frames = lba + 150;
            Assert.Equal(Bcd(frames / 75 / 60), sector[12]);
            Assert.Equal(Bcd(frames / 75 % 60), sector[13]);
            Assert.Equal(Bcd(frames % 75), sector[14]);
            Assert.Equal(2, sector[15]);
            Assert.True(sector.Slice(16, 4).SequenceEqual(sector.Slice(20, 4)), $"subheader copies of sector {lba}");

            bool form2 = Disc.Sectors[lba].Form2;
            Assert.Equal(form2, (sector[18] & 0x20) != 0);
            SectorCheck check = EdcEcc.Check(sector);
            Assert.Equal(EdcResult.Good, check.Edc);
            Assert.Equal(form2 ? EccResult.NotApplicable : EccResult.Good, check.Ecc);
        }
    }

    [Fact]
    public void Cooked_Sectors_Are_Bytes_24_To_2071_Of_The_Matching_Raw_Sector()
    {
        byte[] raw = Disc.RawImage();
        byte[] cooked = Disc.CookedImage();
        Assert.Equal(Disc.SectorCount * SectorSizes.UserData, cooked.Length);
        for (int lba = 0; lba < Disc.SectorCount; lba++)
        {
            Assert.True(
                Raw(raw, lba).Slice(24, 2048).SequenceEqual(cooked.AsSpan(lba * 2048, 2048)),
                $"cooked sector {lba}");
        }
    }

    [Fact]
    public void Volume_Descriptors_Are_A_Pvd_Then_The_Set_Terminator_From_Lba_16()
    {
        byte[] cooked = Disc.CookedImage();
        Assert.Equal(1, cooked[16 * 2048]);
        Assert.Equal("CD001"u8.ToArray(), cooked.AsSpan(16 * 2048 + 1, 5).ToArray());
        Assert.Equal(1, cooked[16 * 2048 + 6]);
        Assert.Equal(255, cooked[17 * 2048]);
        Assert.Equal("CD001"u8.ToArray(), cooked.AsSpan(17 * 2048 + 1, 5).ToArray());
        Assert.Equal(1, cooked[17 * 2048 + 6]);
    }

    [Fact]
    public void Pvd_Fields_Are_Consistent()
    {
        ReadOnlySpan<byte> pvd = Disc.CookedImage().AsSpan(16 * 2048, 2048);

        Assert.Equal("CD-XA001"u8.ToArray(), pvd.Slice(1024, 8).ToArray());
        BothEndian32(pvd, 80, Disc.SectorCount);
        BothEndian16(pvd, 120, 1);
        BothEndian16(pvd, 124, 1);
        BothEndian16(pvd, 128, 2048);

        // Path table size is the real size of the L (and M) table, which both fit in one sector.
        Assert.True(BothEndian32(pvd, 132, null) > 0);
        Assert.Equal(Disc.LPathTableLba, BinaryPrimitives.ReadInt32LittleEndian(pvd[140..]));
        Assert.Equal(Disc.MPathTableLba, BinaryPrimitives.ReadInt32BigEndian(pvd[148..]));
        Assert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(pvd[144..]));
        Assert.Equal(0, BinaryPrimitives.ReadInt32BigEndian(pvd[152..]));

        // Root directory record.
        ReadOnlySpan<byte> root = pvd.Slice(156, 34);
        Assert.Equal(34, root[0]);
        Assert.Equal(Disc.RootLba, BothEndian32(root, 2, null));
        Assert.Equal(Disc.Entry("/").IsoSize, BothEndian32(root, 10, null));
        Assert.Equal(2, root[25]);
        Assert.Equal(1, root[32]);
        Assert.Equal(0, root[33]);
        Assert.Equal(1, pvd[881]);
    }

    [Fact]
    public void Path_Tables_Are_Correct_In_Both_Byte_Orders()
    {
        byte[] cooked = Disc.CookedImage();
        ReadOnlySpan<byte> pvd = cooked.AsSpan(16 * 2048, 2048);
        int size = BothEndian32(pvd, 132, null);
        SyntheticEntry[] directories = Disc.Entries.Where(e => e.IsDirectory).ToArray();

        foreach (bool bigEndian in new[] { false, true })
        {
            ReadOnlySpan<byte> table = cooked.AsSpan((bigEndian ? Disc.MPathTableLba : Disc.LPathTableLba) * 2048, 2048);
            int offset = 0;
            int number = 0;
            var parents = new Dictionary<string, int>();
            while (offset < size)
            {
                int idLength = table[offset];
                Assert.Equal(0, table[offset + 1]);
                int lba = bigEndian
                    ? BinaryPrimitives.ReadInt32BigEndian(table[(offset + 2)..])
                    : BinaryPrimitives.ReadInt32LittleEndian(table[(offset + 2)..]);
                int parent = bigEndian
                    ? BinaryPrimitives.ReadUInt16BigEndian(table[(offset + 6)..])
                    : BinaryPrimitives.ReadUInt16LittleEndian(table[(offset + 6)..]);
                string id = idLength == 1 && table[offset + 8] == 0 ? "" : System.Text.Encoding.ASCII.GetString(table.Slice(offset + 8, idLength));

                SyntheticEntry expected = directories[number];
                Assert.Equal(expected.Lba, lba);
                string path = expected.Path;
                if (path == "/")
                {
                    Assert.Equal(1, parent);
                    Assert.Equal("", id);
                }
                else
                {
                    Assert.Equal(path[(path.LastIndexOf('/') + 1)..], id);
                    string parentPath = path[..path.LastIndexOf('/')];
                    Assert.Equal(Array.FindIndex(directories, d => d.Path == (parentPath == "" ? "/" : parentPath)) + 1, parent);
                }

                parents[path] = parent;
                number++;
                offset += 8 + idLength + (idLength % 2);
            }

            Assert.Equal(directories.Length, number);
            Assert.Equal(size, offset);
        }
    }

    [Fact]
    public void Directories_Hold_Aligned_Xa_Records_That_Never_Cross_A_Sector()
    {
        byte[] cooked = Disc.CookedImage();
        foreach (SyntheticEntry directory in Disc.Entries.Where(e => e.IsDirectory))
        {
            var seen = new List<string>();
            for (int s = 0; s < directory.SectorCount; s++)
            {
                ReadOnlySpan<byte> page = cooked.AsSpan((directory.Lba + s) * 2048, 2048);
                int offset = 0;
                int records = 0;
                while (offset < 2048 && page[offset] != 0)
                {
                    int length = page[offset];
                    Assert.True(length % 2 == 0, $"{directory.Path}: record length {length} is odd");
                    Assert.True(offset + length <= 2048, $"{directory.Path}: record crosses the sector");
                    ReadOnlySpan<byte> record = page.Slice(offset, length);
                    int nameLength = record[32];
                    int systemUse = 33 + nameLength + (nameLength % 2 == 0 ? 1 : 0);
                    Assert.Equal(14, length - systemUse);
                    Assert.Equal((byte)'X', record[systemUse + 6]);
                    Assert.Equal((byte)'A', record[systemUse + 7]);
                    Assert.True(record[(systemUse + 9)..].SequenceEqual(new byte[5]), "reserved XA bytes");
                    Assert.Equal(0, BinaryPrimitives.ReadUInt16BigEndian(record[systemUse..]));
                    Assert.Equal(0, BinaryPrimitives.ReadUInt16BigEndian(record[(systemUse + 2)..]));
                    ushort attributes = BinaryPrimitives.ReadUInt16BigEndian(record[(systemUse + 4)..]);
                    bool isDirectory = (record[25] & 2) != 0;
                    if (isDirectory)
                    {
                        Assert.Equal(SyntheticDisc.DirectoryAttributes, attributes);
                    }

                    if (nameLength > 1 || (record[33] != 0 && record[33] != 1))
                    {
                        string name = System.Text.Encoding.ASCII.GetString(record.Slice(33, nameLength));
                        seen.Add(name);
                        string path = (directory.Path == "/" ? "" : directory.Path) + "/" + name.Split(';')[0];
                        SyntheticEntry expected = Disc.Entry(path);
                        Assert.Equal(expected.Lba, BothEndian32(record, 2, null));
                        Assert.Equal(expected.IsoSize, BothEndian32(record, 10, null));
                        Assert.Equal(expected.IsDirectory, isDirectory);
                        Assert.Equal(expected.XaAttributes, attributes);
                        Assert.Equal(expected.XaFileNumber, record[systemUse + 8]);
                        if (!isDirectory)
                        {
                            Assert.EndsWith(";1", name);
                        }
                    }

                    offset += length;
                    records++;
                }

                Assert.True(records > 0, $"{directory.Path}: empty sector {s}");
            }

            // Names are sorted in byte order, as ECMA-119 requires.
            Assert.Equal(seen.OrderBy(n => n, StringComparer.Ordinal), seen);
        }
    }

    [Fact]
    public void One_Directory_Spans_Several_Sectors()
    {
        SyntheticEntry data = Disc.Entry("/DATA");
        Assert.True(data.SectorCount >= 3);
        Assert.Equal(data.SectorCount * 2048, data.IsoSize);
        Assert.Equal(SyntheticDiscBuilder.DataFileCount, Disc.Entries.Count(e => !e.IsDirectory && e.Path.StartsWith("/DATA/N", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_Form1_File_Has_A_Size_That_Is_Not_A_Multiple_Of_2048()
    {
        SyntheticEntry odd = Disc.Entry("/ODD.BIN");
        Assert.Equal(5000, odd.IsoSize);
        Assert.Equal(3, odd.SectorCount);
        Assert.Equal(3, odd.Form1Sectors);
        Assert.Equal(0, odd.Form2Sectors);
        Assert.Equal(SyntheticDisc.Form1FileAttributes, odd.XaAttributes);
    }

    [Theory]
    [InlineData("/SOUND.XA", 16, 4, 12, SyntheticDisc.XaFileAttributes, 1)]
    [InlineData("/MOVIE/MOVIE.MOV", 20, 4, 16, SyntheticDisc.MovieAttributes, 2)]
    public void An_Interleaved_File_Mixes_Form1_And_Form2_And_Its_Iso_Size_Is_Sectors_Times_2048(
        string path, int sectors, int form1, int form2, ushort attributes, int fileNumber)
    {
        SyntheticEntry file = Disc.Entry(path);
        Assert.Equal(sectors, file.SectorCount);
        Assert.Equal(sectors * 2048, file.IsoSize);
        Assert.Equal(form1, file.Form1Sectors);
        Assert.Equal(form2, file.Form2Sectors);
        Assert.Equal(attributes, file.XaAttributes);
        Assert.Equal(fileNumber, file.XaFileNumber);

        byte[] raw = Disc.RawImage();
        for (int i = 0; i < sectors; i++)
        {
            ReadOnlySpan<byte> sector = Raw(raw, file.Lba + i);
            Assert.Equal(fileNumber, sector[16]);
            Assert.Equal(Disc.Sectors[file.Lba + i].Form2, (sector[18] & 0x20) != 0);
        }

        // The last sector of the file carries the end-of-file and end-of-record bits.
        Assert.Equal(0x81, Raw(raw, file.Lba + sectors - 1)[18] & 0x81);
    }

    [Fact]
    public void Directory_And_File_Attributes_Match_The_Values_Measured_On_The_French_Disc()
    {
        Assert.All(Disc.Entries.Where(e => e.IsDirectory), e => Assert.Equal((ushort)0x8D55, e.XaAttributes));
        Assert.Equal((ushort)0x0D55, Disc.Entry("/SYSTEM.CNF").XaAttributes);
        Assert.Equal((ushort)0x1555, Disc.Entry("/SOUND.XA").XaAttributes);
        Assert.Equal((ushort)0x3D55, Disc.Entry("/MOVIE/MOVIE.MOV").XaAttributes);
    }

    [Fact]
    public void Extents_Are_Disjoint_And_Inside_The_Volume()
    {
        var used = new HashSet<int>();
        foreach (SyntheticEntry entry in Disc.Entries)
        {
            for (int i = 0; i < entry.SectorCount; i++)
            {
                Assert.True(entry.Lba + i < Disc.SectorCount, entry.Path);
                Assert.True(used.Add(entry.Lba + i), $"{entry.Path} overlaps at {entry.Lba + i}");
            }
        }

        Assert.DoesNotContain(used, l => l < 20);
    }

    private static int BothEndian32(ReadOnlySpan<byte> bytes, int at, int? expected)
    {
        int little = BinaryPrimitives.ReadInt32LittleEndian(bytes[at..]);
        int big = BinaryPrimitives.ReadInt32BigEndian(bytes[(at + 4)..]);
        Assert.Equal(little, big);
        if (expected is not null)
        {
            Assert.Equal(expected.Value, little);
        }

        return little;
    }

    private static void BothEndian16(ReadOnlySpan<byte> bytes, int at, int expected)
    {
        Assert.Equal(expected, BinaryPrimitives.ReadUInt16LittleEndian(bytes[at..]));
        Assert.Equal(expected, BinaryPrimitives.ReadUInt16BigEndian(bytes[(at + 2)..]));
    }
}
