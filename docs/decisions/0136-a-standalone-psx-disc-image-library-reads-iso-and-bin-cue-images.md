# ADR-0136: A standalone PS1 disc image library reads .iso and .bin/.cue images

- **Status**: Accepted
- **Date**: 2026-11-07
- **Source**: this chantier: the author's answers of 2026-11-07 (decisions D1 to D5 of `ai-agent/tasks/psx-disc-image-tasks.md`)

## Context

- The data of Alundra reach the converter in two hops: `AlundraDataExtractor` (in the `alundra-datas-analyser` submodule) reads a folder of files already extracted from the disc and writes `data-extracted/`, then the converter reads `data-extracted/`.
- The extracted folder `Alundra (France)_extracted` holds 2048 bytes per sector. On the French image (one `MODE2/2352` track, 257,741 sectors, 20 files), six files hold Form 2 sectors (`ARAN_XA.XA`, `ENDING.XA`, the four `MOVIE/*.MOV`), whose payload is 2324 bytes: the folder loses 276 bytes per Form 2 sector, the XA audio loss already recorded by ADR-0076. Measured by `ai-agent/tasks/psx-disc-image/probe_disc.py` and `compare_extracted.py`.
- The analyser's `PsxSdk/Cd/CdImageReader.cs` reads raw or cooked images but has no cue sheet support, guesses the sector size from the file length (an `.iso` whose length is a multiple of 301,056 bytes is read as raw), hard-codes the Mode 2 user data offset, and reads neither the XA attributes nor the subheader.
- The repository is MIT. The local references for disc images are pcsx-redux (`third_party/cueparser`, `third_party/iec-60908b` and `src/supportpsx` are MIT, `src/cdrom` is GPL-2.0-or-later), mkpsxiso (GPL-2.0), PSXPackager (MIT), and SabreTools.Serialization (MIT, cloned for this chantier).

## Decision

- A new project `PsxDiscImage`, with `PsxDiscImage.Tests`, lives in this repository and in `alundra-casaengine-project-converter.slnx`. It depends on the .NET base class library only, never on Alundra code.
- It reads `.cue`/`.bin` images with one or several `FILE` and `TRACK` entries (`MODE2/2352`, `MODE1/2352`, `MODE1/2048`, `AUDIO` tracks listed but not decoded, `PREGAP`, `INDEX 00`, `POSTGAP`), lone `.bin` images, and cooked 2048-byte `.iso` images; the ISO 9660 file system with its CD-ROM XA attributes; each file as a user-data stream (2048 bytes per sector) or as raw sectors (subheader and 2324-byte Form 2 payload included); EDC and ECC checks are optional.
- It is built from existing software, not from a new analysis: the behaviour of the references guides it.
- Out of scope: CHD, ECM, PBP, CCD and MDS images, Joliet, writing images.

## Consequences

- The future generator (ADR-0137) can read the game data straight from the disc image, Form 2 sectors included, with no extracted folder.
- The library is tested on synthetic discs and, behind an explicit opt-in, on the local disc images against facts measured by an independent Python probe.
- How the references may be reused under the repository's MIT licence is point P1 of the plan, settled when the plan is approved.
- The analyser's `CdImageReader` stays as it is for now; whether it is replaced is decided with the generator.
- Supporting another container (CHD, ECM, PBP) later is a new decision.
