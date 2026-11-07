# ADR-0141: Only the French Alundra disc is accepted, by its BOOT line and the SHA-1 of the nine input files

- **Status**: Accepted
- **Date**: 2026-11-07
- **Source**: this chantier: decision D3 of `ai-agent/tasks/project-generator-tasks.md` (the author's answer of 2026-11-07) and the measurements of task T3.2 (`ai-agent/tasks/project-generator/t3.2-measure/measure.txt`)

## Context

- The generator (ADR-0137, ADR-0139) reads the disc image and must produce the project the old chain produces from the French disc. The constants of the analyser and the reference project were validated on the French disc only.
- Decision D3: the French version only; the other versions are refused with a clear message.
- Nine local images were measured with `PsxDiscImage` in task T3.2: the French Alundra, the Spanish Alundra, two US Alundra images (identifiers `alundra-us-v11` and `alundra-v11`, whose measured files are identical), the Japanese Alundra, two other PlayStation game images (identifiers `ff7-us-d1` and `pe-us-d1`), and two images without a `SYSTEM.CNF` (`psx-runtime-44`, `psx-tools-35`). Among the seven that have a `SYSTEM.CNF`, the `BOOT` line of `SYSTEM.CNF` isolates the French disc: it is `cdrom:\SLES_011.98;1`, the Spanish `cdrom:\SLES_012.58;1`, the two US images `cdrom:\SLUS_005.53;1`, the Japanese `cdrom:\SCPS_100.35;1`, `ff7-us-d1` `cdrom:\SCUS_941.63;1` and `pe-us-d1` `cdrom:\SLUS_006.62;1`; the two images without a `SYSTEM.CNF` have no `BOOT` line and are refused for that reason.
- A rule on the executable alone would accept the Spanish disc: it has the same executables as the French one, while its `DATAS.BIN` and `ETC_RES.R` differ.
- The generator reads nine files from the disc: `DATA/DATAS.BIN`, `DATA/BALANCE.BIN`, `DATA/SOUND.BIN`, `DATA/ETC_RES.R`, `ALUN_CD.EXE`, `CLOSING.EXE`, `TAKI/SCREEN/FONT3.TIM`, `TAKI/SCREEN/WIND.CL`, `TAKI/SCREEN/WIND.TX`.

## Decision

- An image is accepted only when both hold: the `BOOT` value of `SYSTEM.CNF` is exactly `cdrom:\SLES_011.98;1`, and each of the nine input files exists on the disc with exactly the SHA-1 measured on the French disc (computed over the `Size` bytes of the file's user data).
- Any other image is refused before anything is written, with one message line on stderr and exit code 1: no `SYSTEM.CNF`, no `BOOT` line, the `BOOT` value found against the one expected, the missing file, the file whose SHA-1 differs, or the reason the image could not be read.
- The `BOOT` line tells the versions apart. The SHA-1 values guarantee that the data is the original French dump on which the analyser's constants and the reference project were validated: without them, a modified French image would be accepted.
- The expected values are in `alundra-project-generator/FrenchDisc.cs` (`DiscReference.French`). They were compared mechanically with `measure.txt` by the verifier of task T3.2.
- Supporting another dump or another version of the game is a new decision: it needs its own measurement of the files, its own reference and its own comparison with the output of the old chain.

## Consequences

- A French image that is not bit-for-bit the original dump is refused, even if it is a valid disc.
- The nine files are hashed on every run (the hashing is part of reading the disc).
- Of the nine images measured, only the French one is accepted; the Spanish one is refused although it shares the executables.
- The rule is covered by unit tests on synthetic data and by `RealDisc` tests on the nine local images (opt-in, `PSXDISCIMAGE_REALDISC_PATHS`); a mutation of one SHA-1 digit made the French test fail (task T3.2).
- Open point O3 of the plan: some hand-made ISO images stop the program on an unhandled exception instead of a refusal. No image is accepted by mistake.
