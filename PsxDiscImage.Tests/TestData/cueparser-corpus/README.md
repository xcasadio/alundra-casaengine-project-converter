# cueparser test corpus

Copy of the test corpus of `cueparser`, the MIT-licensed cue sheet parser of pcsx-redux (see `LICENSE` in this folder).

## Provenance

- Repository: `D:/development/repo/pcsx-redux/third_party/cueparser` (its own git repository), commit
  `e5cab4bb31ea2ff8bf09c18e01c48af50fe9d092`, checked out inside pcsx-redux
  (https://github.com/grumpycoders/pcsx-redux) commit `f5aac1bd093291dce603553fd3bd3a3628e43d99`.
- Path in that repository: `tests/corpus`, plus the root `LICENSE`.
- 55 cue sheets (`*.cue`, 38 of them named `bad-*`), 55 expected outputs (`*.gold`) and 45 size descriptions (`*.sizes`).
- The files are the exact blobs stored in cueparser's git (`git cat-file blob HEAD:<path>`), not the working-copy
  files, which a Windows checkout converts to CRLF. Every file is LF, except `rem-crlf-tabs-no-newline.cue` (CRLF on
  purpose) and `bad-empty.cue` (empty). The `.gitattributes` of this folder (`* -text`) stops this repository from
  converting them.

## Formats (summary of cueparser's `tests/README.md` and `tests/cuedump.c`)

cueparser only asks the data files for their size. A sheet's data files are therefore described by a `.sizes` file with
the same name as the `.cue`: one `<size in bytes> <filename>` per line. A FILE that is not listed does not exist.
Ten sheets have no `.sizes` file because they fail before any FILE is looked up.

The `.gold` file is what `cuedump` prints for the sheet: either one line `error <message>`, or the track table, then
the line `exit 0` (23 would mean LeakSanitizer found a leak).

```
tracks <count>
catalog <13 characters>               (only if given)
isrc <12 characters>                  (only if given before any TRACK)
track <NN> <AUDIO|DATA|UNKNOWN>[ compressed] file "<name>" refs <n>
  isrc <12 characters>                (only if given)
  flags [DCP] [4CH] [PRE] [SCMS]      (only if any)
  fileOffset <int> size <sectors> postgap <sectors> indexCount <highest INDEX number>
  index <NN> <absolute sector> <MM:SS:FF>      (one per index number from 0 to indexCount)
  redux start <MSF> pregap <sectors> byteOffset <bytes> length <sectors>
```

- `fileOffset`: sector at which the FILE begins in the disc (negative when the first INDEX cuts sectors off its start).
- `size`: length of the track in sectors, including its pregap but not its postgap.
- `index 00` is the pregap start and may be implicit (copied from index 01 when the sheet gives no INDEX 00).
- `redux`: what pcsx-redux derives from the table: `start` = index 01 + 150 as MSF, `pregap` = index 01 minus index 00,
  `byteOffset` = (index 01 minus fileOffset) * 2352, `length` = `size`.
- `refs` is a reference count of the FILE object: an implementation detail of cueparser, ignored by the tests here.

The sheets come from: `nugget-cdrom-test` (the disc written by nugget's `create-test-iso.lua`), `redux-1137-castlevania`
(pcsx-redux issue 1137; its bin size is a guess), `single-bin-three-tracks` and `index00-cut` (cueparser issues 1 and 3);
the rest are written for the case they are named after, and `bad-*` are malformed.

## Use in this repository

`PsxDiscImage.Tests/Cue/CueparserCorpusTests.cs` parses and lays out every sheet and compares the result with its
`.gold`. The only deliberate deviation is `bad-mode1-2048`: cueparser rejects MODE1/2048, this library accepts it
(plan P3); the test holds a hand-written expected table for it.
