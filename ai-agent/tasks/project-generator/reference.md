# T0.2 — Reference of the old chain and exclusion set E

Measured on 2026-11-07 in the worktree `.claude/worktrees/project-generator` (branch `chantier/project-generator`,
analyser `3cde0f8`, engine `92d8e847`), work folder `D:/development/repo/alundra-generator-work/t0.2`.

## Initial state and commands

- Every run writes into new, empty folders created by `run_old_chain.sh` (it refuses an existing folder).
- Executables run directly (no `dotnet run`, so no launch profile applies), with absolute paths:
  - extractor: `alundra-datas-analyser/AlundraTools/AlundraDataExtractor/bin/Release/net9.0-windows/AlundraDataExtractor.exe`
    (Release build, default options: Compact layouts, `--tick pal`), working directory = its own folder, with the
    tracked `AlundraTools/AlundraTools/EntityNames.csv` copied beside it (`AlundraEngine/EntityNames.cs:19-21` reads it
    from the working directory or the executable's folder);
  - converter: `alundra-casaengine-project-converter/bin/Debug/net9.0-windows/alundra-casaengine-project-converter.exe`,
    working directory = its own folder.
- Input: `D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted`.
- Command: `bash ai-agent/tasks/project-generator/run_old_chain.sh <worktree> D:/development/repo/alundra-generator-work/t0.2 1 2`
  → `data-extracted-1`, `project-1` (project A), `data-extracted-2`, `project-2` (project A′).

## Durations (`durations.tsv`, sequential runs, D11: reported, not judged)

| Run | Extraction | Conversion |
|---|---|---|
| 1 | 72.3 s | 65.9 s |
| 2 | 85.4 s | 82.2 s |

Both extractions: "Extracted BGM: rendered=45 silent=1 failed=0 (of 46)". Both conversions: "Output: 24082 files,
1868,96 MB", "Verification: PASSED (20132 loaded, 2477 existence-checked)".

## Extraction difference set

`diff -rq data-extracted-1 data-extracted-2`: **0 differences**. The extraction is repeatable.
Informative: `diff -rq data-extracted-1 <main checkout>/data-extracted`: **0 differences** (the repository copy equals a
fresh extraction at `3cde0f8`).

## Manifests and E

- `tools/manifest.py` (SHA-1 per file, excludes `Alundra.dll`, `Alundra.pdb` at the root and `.casaeditor/`):
  - project A: 24083 files, manifest SHA-1 `d869b631bb5ae3e0c2ff22710991bc52afabc4ff`;
  - project A′: 24083 files, manifest SHA-1 `8f6258d13c7d9c3d020a586240bd8a1888260dcb`.
- `tools/diff_manifests.py`: ADDED 0, REMOVED 0, CHANGED 1 (`report.json`).
- **E = { `report.json` }** at file level; `report.json` itself is compared after normalization (below).

## report.json normalization

- Raw differences between A and A′ (`compare_reports.py … NONE`): 17 — `Messages[0]` (the absolute output root) and the
  16 duration values (`Metrics.TotalDurationSeconds` and the 15 values of `Metrics.PhaseDurationsSeconds`).
- Normalization (`tools/compare_reports.py`): roots replaced by `<OUT>` (output folder as passed) and `<IN>` (input
  folder) in every string of `Messages`, `Warnings`, `WarningsByCategory` and `Errors`; then the mask, element by element:
  `Metrics.TotalDurationSeconds` and every value of `Metrics.PhaseDurationsSeconds` (the phase names are still compared).
  No list or object is masked as a whole; the script refuses such a mask.
- Result A vs A′: **equal after normalization** (exit 0).
- Proofs that the comparison fails on a hand edit (copies of A′'s report in `t0.2/proof/`, each compared with A's):
  counter `Counters.Assets` + 1 → 1 difference, exit 1; `Warnings[0]` changed → 1 difference, exit 1; `Messages[4]`
  removed → 2 differences, exit 1.

## Inventory of the report strings that hold a path or a file name (`tools/inventory_report_strings.py`, report A)

21 strings, 16 with a path or a file name:

| Element | Content | Handling |
|---|---|---|
| `Messages[0]` | output root (absolute) | `<OUT>` token |
| `Messages[1]` | `AssetInfos.json` | constant text, compared |
| `Messages[4]` | relative project path `Maps\The Klark\…-389.world` | constant text, compared |
| `Messages[5]` | text citing `BALANCE.BIN.json` (`Writers/UiWriter.cs:292-293`) | constant text, compared; T8.1 exception |
| `Warnings[0..1]`, `WarningsByCategory[1]` | `maps.json` duplicate ids | constant text (non-disc input), compared |
| `Warnings[2..4]`, `WarningsByCategory[0]` | `EntityNames.csv` bank names | constant text (non-disc input), compared |

No string cites an intermediate file under the input root (`<IN>/…`): no extra rule is needed for `mapping.md`.

## Kept and removed outputs (disk)

`D:` had 39 GB free before T0.1 and 27 GB after these runs (each extraction ≈ 4.0 GB, each project ≈ 1.9 GB).
Kept as the references of the chantier: `data-extracted-1`, `project-1` (A), the two manifests, the logs. The second run
(`data-extracted-2`, `project-2`) is removed once this file records its comparisons: the run is repeatable (0
extraction difference, manifests equal outside `report.json`) and its manifest stays. Later verification outputs are
removed the same way after their comparison is recorded, so that free space stays above the 10 GB threshold of T0.1.
