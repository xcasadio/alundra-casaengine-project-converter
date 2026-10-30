# E20.eC T0: starting state (measured 2026-10-30, parent HEAD da47d0a5)

Facts only; every number below was measured in this session. `<scratch>` = `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad`.

## Repositories
- Parent: branch `chantier/theme2-attaques-objets`, HEAD `da47d0a5`. `git status --short` before T0: ` m CasaEngineMonogame`, ` m alundra-datas-analyser`,
  `?? tools/Convert-All-AlundraSaves.ps1`, `?? tools/Convert-AlundraSave.ps1`, `?? tools/Saves/renommages-2026-10-22.tsv`, `?? tools/dll-structure/__pycache__/`
  (author's files, never indexed). The recorded pointer `alundra-datas-analyser` is `d6879724ea9f178addd2c1b2c1543e0fbed0c34a`.
- Analyser: HEAD, `master` and `origin/master` all `d6879724ea9f178addd2c1b2c1543e0fbed0c34a`; branch `chantier/e20er-tilecuteffectid`
  (the author pushed E20.eR since the plan was written: the plan says `origin/master` `fc16872`, a recount, not a stop). `git status --short`:
  ` M MGUI`, `?? AlundraTools/log.txt`. `MGUI` HEAD `3db3c769f5f6be3e6a746291a41245a996c13506`.

## Calm window and space
- `tasklist`: no game, no Launcher, no editor. The `dotnet.exe` processes are the Serena Roslyn language servers (6) and MSBuild node-reuse workers (7).
- Free space on D: 69 GB (`df -h /d`; the plan says 72 GB on 2026-10-27).

## Extracted data
- `diff -rq "Alundra Remake/remaster-data-extracted" data-extracted`: empty. 4 536 files on each side.

## Project `alundra-project/` (before any change)
- `find alundra-project -type f`: 24 107 files; sum of sizes 1 955 512 121 bytes; `report.json` 9 284 bytes.
- `report.json`: `OutputFileCount` 24 107, `OutputSizeBytes` 1 955 375 083, `Errors` 0, `Warnings` 6, `Counters` 169, `Messages` 7, `TotalDurationSeconds` 62,266.
- Manifest `m0` (`python -I manifest.py alundra-project <scratch>/eC-run/m0.txt`): 24 104 files, manifest SHA-1 `d1a66b34ffc5e910bb2bf6bb8bec34ff43f8d8cb` = the expected value.
- `alundra-project/Alundra.dll` SHA-1 `d7b153e698b13cfbee43acd7771eceda80b51715`; `Alundra.pdb` SHA-1 `f79dfd09d10a45f2b4f7d0d4757c783e2944119f`
  (unchanged after the Release builds and test runs below, copy neutralised).

## Tests (Release, `CustomAfterMicrosoftCommonTargets=skipcopy.targets`, `--blame-hang-timeout 60s`)
- `alundra-casaengine-project-converter.Tests`: 854 passed, 0 failed, 0 skipped (35 s).
- `Alundra.Tests`, seven disjoint partitions (`<scratch>/eC-run/part.sh`): 635 + 332 + 598 + 1 332 + 905 + 2 285 + 2 322 = 8 409 passed, 0 failed, 0 skipped
  (4 m 8 s, 3 m 35 s, 4 m 22 s, 1 m 10 s, 2 m 4 s, 5 m 28 s, 1 m 38 s).
- The runs rewrote the line endings of the four `docs/hero-trace-389-*.txt`; `git diff --ignore-cr-at-eol --quiet -- docs/` was clean; restored by `git checkout --`.

## Dry-run replay (copy of `dry_run.sh`, `S` = `<scratch>/eC-dry2`)
- Release build exit 0; extraction exit 0 in 68 s; 4 536 files; `diff -rq` against `data-extracted/`: 483 lines.
- The set of relative paths equals `expected_extract_changes.txt` (483 paths, `diff` of the sorted sets empty).
- The console equals `extract_stdout_dry_run.log` once CR are stripped, except the output folder path (line 2).
- `diff -rq` between the replay extraction and the 2026-10-27 extraction (`eC-dry/extract-new`): 0 lines.
