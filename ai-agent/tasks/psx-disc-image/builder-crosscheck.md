# T4.1 - Independent cross-check of the synthetic disc builder

Date: 2026-11-07. Working directory: the worktree root. Python 3.14.2, standard library only, `python -I`.

The builder (`PsxDiscImage.Tests/Fixtures/SyntheticDiscBuilder.cs`) is checked by two scripts that share no code with it
or with the C# library: `probe_disc.py` (reads the raw 2352 image and walks ISO 9660 itself) and `crosscheck_cooked.py`
(cooked image against raw image). The C# ISO 9660 reader does not exist yet (T4.2).

## Producing the two images

The builder tests write both images on every run (test `Images_Are_Written_To_The_Test_Output_Folder_For_The_Python_Cross_Check`):

```
dotnet test PsxDiscImage.Tests/PsxDiscImage.Tests.csproj --filter "Category!=RealDisc" --blame-hang-timeout 5m
ls -l PsxDiscImage.Tests/bin/Debug/net9.0/synthetic
```

```
-rw-r--r-- 1 casad 197609 301056 synthetic-cooked.iso      (147 x 2048)
-rw-r--r-- 1 casad 197609 345744 synthetic-raw.bin         (147 x 2352)
```

## Intended content (from the builder model)

| Path | LBA | ISO size | Sectors | XA attributes | XA file no. | Form 1 | Form 2 |
|---|---|---|---|---|---|---|---|
| `/` (root directory) | 20 | 2048 | 1 | 0x8D55 | 0 | 1 | 0 |
| `/DATA` | 21 | 6144 | 3 | 0x8D55 | 0 | 3 | 0 |
| `/MOVIE` | 24 | 2048 | 1 | 0x8D55 | 0 | 1 | 0 |
| `/DATA/SUB` | 25 | 2048 | 1 | 0x8D55 | 0 | 1 | 0 |
| `/ODD.BIN;1` | 26 | 5000 | 3 | 0x0D55 | 0 | 3 | 0 |
| `/SOUND.XA;1` | 29 | 32768 | 16 | 0x1555 | 1 | 4 | 12 |
| `/SYSTEM.CNF;1` | 45 | 70 | 1 | 0x0D55 | 0 | 1 | 0 |
| `/DATA/N000.DAT;1` ... `/DATA/N079.DAT;1` | 46 ... 125 | 100 ... 179 | 1 each | 0x0D55 | 0 | 1 each | 0 |
| `/MOVIE/MOVIE.MOV;1` | 126 | 40960 | 20 | 0x3D55 | 2 | 4 | 16 |
| `/DATA/SUB/DEEP.BIN;1` | 146 | 10 | 1 | 0x0D55 | 0 | 1 | 0 |

Volume space 147 sectors, L path table at 18, M path table at 19, PVD at 16, set terminator at 17.

## Raw image: probe_disc.py

```
python -I ai-agent/tasks/psx-disc-image/probe_disc.py PsxDiscImage.Tests/bin/Debug/net9.0/synthetic/synthetic-raw.bin
```

Output (the 80 `/DATA/N0xx.DAT;1` lines are identical in shape; first and last shown):

```
image: PsxDiscImage.Tests/bin/Debug/net9.0/synthetic/synthetic-raw.bin
bytes: 345744  %2352=0  %2048=1680  sectors=147
PVD id: b'\x01CD001' system: PLAYSTATION volume: SYNTHETIC
volume space=147 block=2048 path table size=48 L@18
CD-XA001 marker at 1024: b'CD-XA001'
  VD lba 17: type=255 id=b'CD001'

path                                         lba       size    sec  xa_attr  fn  forms / channels / sync-mode issues
/DATA                                         21       6144    dir   0x8d55
/DATA/N000.DAT;1                              46        100      1    0xd55   0  {'F1': 1} ch=1 bad=0 extra_su=
  ... (N001 to N078: LBA 47 to 124, sizes 101 to 178)
/DATA/N079.DAT;1                             125        179      1    0xd55   0  {'F1': 1} ch=1 bad=0 extra_su=
/DATA/SUB                                     25       2048    dir   0x8d55
/DATA/SUB/DEEP.BIN;1                         146         10      1    0xd55   0  {'F1': 1} ch=1 bad=0 extra_su=
/MOVIE                                        24       2048    dir   0x8d55
/MOVIE/MOVIE.MOV;1                           126      40960     20   0x3d55   2  {'F1': 4, 'F2': 16} ch=1 bad=0 extra_su=
/ODD.BIN;1                                    26       5000      3    0xd55   0  {'F1': 3} ch=1 bad=0 extra_su=
/SOUND.XA;1                                   29      32768     16   0x1555   1  {'F2': 12, 'F1': 4} ch=3 bad=0 extra_su=
/SYSTEM.CNF;1                                 45         70      1    0xd55   0  {'F1': 1} ch=1 bad=0 extra_su=

total sectors=147 volume space=147 files+dirs covered=126 uncovered in [24, volume)=0
sectors after volume space: 0
```

Reading: every path, LBA, size, XA attribute, XA file number and Form 1 / Form 2 count equals the intended table above
(the root directory is not listed by the probe; its record is the 34-byte one in the PVD, and its XA record is checked by the
builder tests). `extra_su=` empty means every XA system-use area is exactly 14 bytes. `bad=0`: every file sector has sync and
mode 2. The 80 `N0xx` lines were counted with `grep -c`: 80. The `/DATA` directory spans 3 sectors (6144 bytes), read by the probe over its
`(length + 2047) // 2048` sectors: all 80 + 1 sub-directory + 2 dot records were found.

## Cooked image: crosscheck_cooked.py

```
python -I ai-agent/tasks/psx-disc-image/crosscheck_cooked.py PsxDiscImage.Tests/bin/Debug/net9.0/synthetic/synthetic-raw.bin PsxDiscImage.Tests/bin/Debug/net9.0/synthetic/synthetic-cooked.iso
```

```
raw:    PsxDiscImage.Tests/bin/Debug/net9.0/synthetic/synthetic-raw.bin
        345744 bytes, 147 sectors
cooked: PsxDiscImage.Tests/bin/Debug/net9.0/synthetic/synthetic-cooked.iso
        301056 bytes, 147 sectors
OK: all 147 cooked sectors equal bytes 24..2071 of the matching raw sector
```

Together with the raw check above, this proves the cooked image without reading its file system a second time.

## Note

147 x 2048 = 301 056 = 128 x 2352: the cooked image has exactly the size that is ambiguous for a reader that guesses the sector size
from the size alone (the `CdImageReader` case of plan P4). It is a useful accident for T4.2 / T3.1-style detection tests, not a defect.
