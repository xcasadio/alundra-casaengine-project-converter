# Annex of `docs/plan-bgm-tick-pal.md`

Evidence and scripts for the plan that renders the music on the PAL tick of the binary.

## `model/`: independent timing model of the sequencer

- `seqmodel.py`: a read-only timing model of the libsnd sequencer as ported in the analyser
  (`SoundManager.cs`: per-tick advance, event deltas x10, rounded open-time bpm, truncated meta-Q bpm, CC 99/98/6 loop
  semantics as in `docs/plan-e19-loop-annexe/disc/loopmodel.py`). Its parameter `R` is the rate global
  `0x801F6CE0`, used both in the tempo formula and as the tick count. Usage: `python -I seqmodel.py R [idx ...]`.
  It reads three files by absolute path: `SoundBin.cs` of the analyser (the table `MusicSeqVabOffsets`),
  `SOUND.BIN` of `Alundra (France)_extracted`, and `docs/plan-e19-loop-annexe/disc/loops.tsv`.
- `model60.jsonl`: its output at `R = 60` (46 tracks): `LS`, the jumps `J` (J1, J2) and `end`, in ticks, next to the
  `loops.tsv` columns.
- `compare.py` and `compare.jsonl`: the model at `R = 60` against `R = 50` (tempo integer `T`, speed ratio, event
  shifts, J1 and J2 in ticks and in samples). The samples and milliseconds in `compare.jsonl` assume exactly 50 Hz
  (882 samples per tick); the plan replaces 50 Hz by the measured PAL rate (T0.1).

## T0.1 and T0.2

- `t0.1-pal-rate.md` and `t0.1/`: the display mode of the binary (PAL, non-interlaced) and the retained tick rate,
  49.761 Hz (decision D6).
- `oracle_pal.py`: checks the model at `R = 60` against `loops.tsv` (46 tracks) and against the 60 Hz first-note
  table `DriverFirstNoteFrames` (43 tracks), then writes `oracle-pal.tsv`: ticks at `R = 50` (LS, J1, J2, end,
  first note) and samples on the grid `start(n) = floor(n * 44100 / 49.761)`. `seqmodel.py` records the tick of the
  first note-on with a non-zero velocity in the attribute `first_note`; its printed output is unchanged.
- `oracle-pal.tsv`: one row per track 1 to 46. For a looping track: `LoopStartFrame = J1_50`,
  `LoopStartSample = start(J1_50)`, `Frames = J2_50`, `WavBytes = 44 + 4 * start(J2_50)`,
  `LastTickSamples = start(J2_50) - start(J2_50 - 1)`. For a one-shot track only the end tick is predicted;
  `MinFramesOneShot = End_50 + 1` bounds its `Frames`, captured after the re-extraction (plan P9).

Provenance of `model/`: written on 2026-11-06 by a fresh verifier, in a read-only verification pass of the PAL tick finding (the
analysis of the third-party Alundra recompilation). `loopmodel.py` could not be used, because its dependency
`recipe-1005/ding-verify/v_seq.py` is not in the repository.

Re-check in the main session on 2026-11-06: `python -I seqmodel.py 60` reproduces `loops.tsv` on the 46 tracks
(38 looping tracks: `LS_frame`, `J1_frame` and `J2_frame` equal; 8 one-shot tracks 26, 36, 37, 38, 40, 42, 43 and
44: `end_frame` equal). The output is byte-identical to `model60.jsonl`.

Limit: the model reproduces the analyser's port, not the binary. `docs/plan-e19-loop-annexe/data/notes.md` section 6
records track 14 at 14 551 / 27 202 in the binary against 14 552 / 27 204 in the analyser.
