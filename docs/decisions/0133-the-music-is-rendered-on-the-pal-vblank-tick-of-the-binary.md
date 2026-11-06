# ADR-0133: The music is rendered on the PAL VBlank tick of the binary

- **Status**: Accepted
- **Date**: 2026-11-06
- **Source**: this chantier: `docs/plan-bgm-tick-pal.md` (decisions D1 to D6, points P1 to P9, approved by the author on 2026-11-06), its annex `docs/plan-bgm-tick-pal-annexe/` (`t0.1-pal-rate.md`, `oracle-pal.tsv`, `t0.3-baseline.md`), and `docs/plan-e19-loop-annexe/disc/notes.md` sections 1.4 and 7, where the 50 or 60 Hz question was left open. Analyser commits `7f58c3e` and `be518f7` (branch `chantier/bgm-tick-pal`). Amends the sample grid stated in the context of ADR-0051.

## Context

- The French `ALUN_CD.EXE` calls `SsSetTickMode(4)` once (`0x8004859C`, `jal 0x8008EC8C`, `a0 = 4`). Its case 4 (jump table `0x8002AAC0` -> `0x8008ED1C`) writes `0x32` (50) to the rate global `0x801F6CE0`, which the tempo formula divides by. On a PAL console (`GetVideoMode() == 1`, `0x8008ED2C`), it writes 5 to the tick mode `0x800C9774` (`0x8008ED30`, `0x8008ED60`): one sequencer tick per VBlank. The recompilation's PAL capture executes exactly that path.
- Alundra drives the GPU in PAL, non-interlaced, 240 lines. `PutDispEnv` (`0x80085518`) sets the PAL bit, and in the PAL capture it never sets the interlace or 480-line bits. psx-spx gives 49.761 Hz for that mode ("PAL mode on PAL video clock, Non-interlaced"), and nocash's note on the same page gives about 49.76 Hz. PCSX-Redux paces PAL at exactly 50 Hz by construction (`FrameRate[] = {60, 50}`), so it cannot measure the console rate.
- The analyser's port forced the rate to 60 twice. `FUN_8008ec8c` hard-coded `0x3C` for mode 4. `FUN_8008df4c`, which also writes `0x3C`, ran after it, whereas the binary runs it before (`SsInit` `0x8008E034`, called at `0x8002C02C`). The extractor rendered 735 samples per tick, so `bgm.json` and `Musics/bgm-manifest.json` counted 60 Hz ticks: `loop_start_sample` = `loop_start_frame` x 735 (ADR-0051, context).
- The US executable calls `SsSetTickMode(1)` (60, NTSC VBlank). The third-party "Alundra PC" renders the US music with the game's code at 60 Hz. It matches the analyser's 60 Hz loop ticks on 45 of the 46 tracks and serves as a witness only.

## Decision

- **D1.** The exported music follows the cadence of the PAL binary's sequencer: rate 50 in the tempo formula and one tick per PAL VBlank. The C# transcription of the analyser is corrected; the music is not rendered by the game's machine code.
- **D2, D6.** The tick rate is the real PAL rate of that display mode, f = 49.761 Hz (49761/1000), not 50 Hz exactly.
- **D3.** Only the extractor changes. The analyser's game (AlundraGame) keeps its 60 Hz tick and its current music.
- **D4.** The constants of the desktop ADSR approximation follow the tick rate; envelope durations in seconds are unchanged.
- **P1, the grid.** Tick n covers the output samples `[start(n), start(n + 1))`, with `start(n) = floor(n x 44100 / f)` (886 or 887 samples per tick). A looping track is written `[0, start(J2))`, `LoopStartSample = start(J1)`, `DurationSeconds = start(Frames) / 44100`; the end crossfade spans the last tick; `FirstAudibleFrame` is the tick that holds the first audible sample.
- **P2, P3.** The cadence is a profile the host gives the sound engine (`SequencerTickProfile`, `SoundBin.TickProfile`). `Desktop60`, the default and AlundraGame's profile, keeps the rate `0x3C`. `PalBinary` writes `0x32` and tick mode 5, as the binary does. `FUN_8008df4c` runs before `FUN_8008ec8c(4)`, in the binary's order, for both profiles.
- **P4, P5.** The extractor takes `--tick pal|desktop60`, with `pal` as the default. It applies to the full export, the new `--extract-bgm` (music only) and the BGM subcommands. `desktop60` stays byte-identical to the former output.
- **D5.** `bgm.json` carries `TickRate`, written last and only at `pal`. The converter carries it into `Musics/bgm-manifest.json` as `tick_rate`, the last field of an entry. It is null when the source has none, which means 60 Hz and 735 samples per tick.
- **P7, P9, the tests.** The real-data music tests expect the predicted oracle `oracle-pal.tsv`, computed by an independent timing model before the re-extraction, plus one capture after it (`oracle_sha256_pal.tsv`: the SHA-256 of each file and of `bgm.json`, and the `Frames` of the one-shot tracks). The byte-prefix guards against the former X2 render are removed: that render is a 60 Hz render with no PAL counterpart, and every byte is guarded by the capture.

## Consequences

- The exported music plays at the French console's speed. The sequencer counts 50 ticks per nominal second but gets 49.761, so a track lasts about 0.48 % longer than its nominal tempo, as on the console; the integer tempo per tick is also rounded at rate 50. Every loop point, length and `loop_start_sample` changes. Track 25 (map 389) now loops back to sample 5 366 160 (tick 6055) instead of 5 344 920.
- The gameplay DLL does not change: it reads `loop_start_sample` only and ignores `tick_rate`. Its test on the real export (D4 of `MusicPlayerTests`) now expects 5 366 160.
- A consumer that converts `frames`, `first_audible_frame` or `loop_start_frame` to time must use `tick_rate`. A manifest without it is on the 60 Hz grid.
- Branches that still carry the 60 Hz oracle (735 per tick, the X2 prefixes) fail their real-data music tests on a PAL extraction until they are rebased. The `data-extracted/` and `alundra-project/` copies of other checkouts must be refreshed after the merge.
- Left open: track 14 differs by one or two ticks between the transcription and the binary (an older tempo question). Tracks 1 and 41 come from `LOADER.EXE`, whose tick mode is not read. And `--verify-bgm`, which chains the tracks on one engine, can throw in `SoundManager.FUN_8009410c` on a stale voice; that is a pre-existing analyser defect, unrelated to the tick.
