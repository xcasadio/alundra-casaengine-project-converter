# ADR-0137: A new alundra-project-generator replaces the extractor and converter chain

- **Status**: Accepted
- **Date**: 2026-11-07
- **Source**: this chantier: the author's answers of 2026-11-07 (decisions D1, D6 and D7 of `ai-agent/tasks/psx-disc-image-tasks.md`)

## Context

- Converting Alundra takes two executables today: `alundra-datas-analyser/AlundraTools/AlundraDataExtractor` writes `data-extracted/` from a folder of extracted disc files, and `alundra-casaengine-project-converter` writes the CasaEngine project from `data-extracted/`.
- The two sides are bound by file names (`data/map_{id}.json`, `tiled/map_{id}.tmj`, `sound/bgm.json`, and others). The converter generates its asset ids deterministically (`alundra-casaengine-project-converter/Ids.cs:7`), so two exports can be compared file by file; whether a whole export is byte-identical across runs is checked in the generator's plan.
- The extractor's readers live in the analyser (`AlundraEngine`: `DatasBin`, `SoundBin`, `BalanceBin`, `Font3`, and others) and open their files by path.

## Decision

- The extraction and the conversion merge into a new project, `alundra-project-generator`, which reads the disc image directly through `PsxDiscImage` (ADR-0136) and writes the CasaEngine project with no intermediate files.
- The current converter is kept to compare the outputs of the two chains; the new generator is validated against it.
- The generator references the analyser's code as a project reference instead of copying it.

## Consequences

- The generator has its own plan, written once `PsxDiscImage` is closed.
- The analyser's readers will need entry points that take a stream or bytes instead of a path; those changes are commits in the analyser submodule.
- Until the generator is validated, both chains coexist; removing the old one is a later decision.
