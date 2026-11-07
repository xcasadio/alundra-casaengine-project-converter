# Third-party notices

`PsxDiscImage` adapts the following third-party code, and nothing else: the two components below, both from the
pcsx-redux repository, are the only external code adapted in `PsxDiscImage/`. Every other source named in code comments
(psx-spx, ECMA-119, ECMA-130, pcsx-redux `supportpsx/iec-60908b.h` and `iso9660-lowlevel.h`) was used as a specification or
to check field order and constants, and no code was taken from it. Code under GPL or other copyleft licences
(pcsx-redux `src/cdrom`, mkpsxiso) was only read to understand a behaviour and was never copied.

## iec-60908b (EDC and ECC)

- Used in: `Sectors/EdcEcc.cs` (EDC polynomial and CRC loop, Reed-Solomon P/Q parity computation, with the header
  bytes zeroed for Mode 2 Form 1). The lookup tables are generated at start-up instead of being copied.
- Upstream: `third_party/iec-60908b/` of the pcsx-redux repository (https://github.com/grumpycoders/pcsx-redux),
  files `edcecc.c` and `tables.c`.

```
MIT License

Copyright (c) 2022 Nicolas "Pixel" Noble

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## cueparser (cue sheet grammar)

- Used in: `Cue/CueSheetParser.cs` and `Cue/StrToLong.cs` (the character-by-character state machine, keyword and
  argument handling, quoting rules, error conditions, the `strtol`-based number and timecode parsing, and the
  implicit-index rules kept in the `Cue` model) and `Cue/DiscLayout.cs` (absolute index sectors, file cutting by the
  first INDEX of a FILE, PREGAP shifting, track lengths, file-size errors). The keyword hash is replaced by
  upper-cased string comparison.
  One deliberate deviation: MODE1/2048 tracks are accepted (stored in 2048-byte sectors).
- The test corpus `tests/corpus` of the same repository is copied unmodified into
  `PsxDiscImage.Tests/TestData/cueparser-corpus/` with its LICENSE (see the README.md there).
- Upstream: `third_party/cueparser/` of the pcsx-redux repository (https://github.com/grumpycoders/pcsx-redux),
  files `cueparser.c`, `cueparser.h` and `disc.h`.

```
MIT License

Copyright (c) 2022 Nicolas "Pixel" Noble

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
