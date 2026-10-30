# E20.eC measured results (2026-10-30)

All values measured in this session. `<scratch>` = `C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad`.
Scripts of the session kept here: `part.sh` (the seven partitions), `check_t6.py` (export check), outputs `check-t6.txt`, `verify-T3.txt`, `edit_doc_T2.txt`.

## Commits
- Parent (branch `chantier/theme2-attaques-objets`, start HEAD `da47d0a5`): `b4c76eee` docs(plan-annex) T0 starting state and the dry run;
  `cd673501` chore(analyser) pointer `d687972` -> `ec80ab1`; `0d5ebc2a` test(maps) the guard `DustEffectIdExportGuardTests` + the comment of
  `CellMetadataWriter.cs` + `docs/formats/cells-companion.md`; `af6abda3` docs(adr) ADR-0116 (highest ADR on all branches was 0115); then this file.
- Analyser (branch `chantier/e20ec-dusteffectid`, created with `switch --no-recurse-submodules -c` from `d687972` = `master` = `origin/master`):
  `ec80ab1` fix(extractor): `TiledMapExporter.cs:276` (+11 bytes) and `AlundraTools/docs/datas-bin-structure.md:79` (+48 bytes); 2 files, 1 line each.
  Committed blobs `a64c9ac1d1db37992b30cd39521909b0b6c7c112` and `5582795382c3860bd7e1532ae3ef33ac65714eda` = the predicted ones.
  Exporter working copy 39 992 bytes, 1 072 CRLF, 0 bare LF; doc working copy 9 321 bytes, 164 CRLF, 6 bytes `0xD7` kept. `rg -c '"C"'` on the exporter: 0 match; `rg -c '"DustEffectId"'`: 1.
  Edits by byte replacement (`rename_exporter.py`, `edit_doc.py replace`). Release build of `AlundraDataExtractor.csproj`: 0 errors (610 warnings).
- Analyser `status --short` before T2 and after T5: ` M MGUI`, `?? AlundraTools/log.txt` (identical). `MGUI` HEAD before and after: `3db3c769f5f6be3e6a746291a41245a996c13506`.

## T1 reference export (HEAD da47d0a5, before any change)
- Exit 0, `Verification: PASSED (20139 loaded, 2477 existence-checked)`, 24 107 files, Duration 59,048 s.
- Manifests (`python -I manifest.py`): m0 `d1a66b34ffc5e910bb2bf6bb8bec34ff43f8d8cb`, m1 `bde787626ecfe83a169f857f7bc9b2674c78e242` (24 104 files each); `m1` vs `m0`: ADDED 0, REMOVED 0, CHANGED 1 = `report.json`.

## T3 re-extraction (Release build of `ec80ab1`, run from `<scratch>/eC-run/` with `EntityNames.csv` copied)
- Output `D:/development/repo/Alundra Remake/remaster-data-extracted-ec` (later renamed `remaster-data-extracted`): exit 0, 83 s, 4 536 files, console equal to the dry run's except line 2 (output path).
- `diff -rq` against `data-extracted/`: 483 lines, 0 "Only in"; path set equal to `expected_extract_changes.txt`.
- `verify_extraction_diff.py` (diff with the `'` quotes stripped): 483 of 483 maps differ only by the renamed property, 483 distinct (0..482), per-file delta +11, total +5 313, values `{7}` (old and new).
- `diff -rq` against the replayed dry-run folder `<scratch>/eC-dry2/extract-new`: 0 lines.

## T4 mirror (PowerShell)
- `robocopy data-extracted -> "Alundra Remake/data-extracted.bak-ec" /E`: 4 536 files, rc 1; `diff -rq` backup vs `data-extracted/`: empty.
- Old remaster renamed `remaster-data-extracted.bak-ec` (`diff -rq` against `data-extracted/` before the mirror: empty); `remaster-data-extracted-ec` renamed `remaster-data-extracted`.
- `robocopy remaster-data-extracted -> data-extracted /MIR`: 4 536 files, rc 1. Final `diff -rq`: empty; 4 536 files each side.
- `rg -l --no-ignore DustEffectId data-extracted`: 483 files; `"name": "C"`: 0. The ten earlier backups (data-extracted.bak-e19g0, -e19g0b, -er, -lb, -x2; remaster-data-extracted.bak-2026-10-03, -e19g0b, -er, -lb, -x2) are present. Nothing deleted.

## T6 red guard, then exports
- `DustEffectIdExportGuardTests` (3 cases: maps 10, 14, 16), `Alundra.Tests` Release before the export: 8 412 run, exactly 3 failures, those 3 cases (`'Overworld ...' has no property 'DustEffectId'`); the six other partitions green.
- `check_names.py --rules` (before the exports and after the last test): 0 finding, 1 known warning (`Session` / `TextBoxGpu.cs:266`).
- Exports (calm window): E1 Duration 63,808 s, E2 58,534 s, E3 62,757 s; all exit 0, `Verification: PASSED (20139 loaded, 2477 existence-checked)`, 24 107 files.
- Deviation from the plan's order: `m2` was taken after export 2 (not after export 1) because export 2 was run straight after export 1 as the plan reads; to still have the "second export" proof, a third export was run and `m3` taken after it. So: `m2` (after E2) vs `m1`: CHANGED 967 = the 966 paths of `predicted_export_changes.tsv` + `report.json`, ADDED 0, REMOVED 0; old SHA-1 mismatches 0, new SHA-1 mismatches 0, new size mismatches 0, size delta +10 626; `m3` (after E3) vs `m2`: CHANGED 1 = `report.json`. The `report.json` after E1 was kept (`report-after-export1.json`): Counters, Messages, Warnings, WarningsByCategory, Errors equal across E1, E2, E3.
- Manifests: m2 `acb8134f2c488ab3a3c923c656c10a956455b8bd`, m3 `95b13fc5d6e896f4eb95b8815aaf9f97f0e59be7`; manifest without `report.json` (m2 and m3): `5d3dc03a1fb90a6968e5e0b8d8b7200bf86b0594`, 24 103 lines, bytes equal to `predicted_manifest_without_report.txt`.
- `AssetInfos.json` identical in m1, m2, m3. `report.json`: Errors 0, Warnings 6 (equal), `OutputFileCount` 24 107 (E1, E2, E3); `OutputSizeBytes` E1 1 955 522 745, E2 1 955 522 742, E3 1 955 522 745.
- `rg -l --no-ignore '"name": "C"' alundra-project`: 0 files; `rg -l --no-ignore DustEffectId alundra-project`: 966 files; `"C": ` in the `.tileMap`: 0.
- `alundra-project/Alundra.dll` `d7b153e698b13cfbee43acd7771eceda80b51715` and `Alundra.pdb` `f79dfd09d10a45f2b4f7d0d4757c783e2944119f` = T0's, until T7.

## T7 suites
- Converter tests (Release, skipcopy): 854 passed, 0 failed (31 s) = T0.
- `Alundra.Tests` Release (skipcopy), seven partitions: 635 + 332 + 598 + 1 332 + 905 + 2 285 + 2 325 = 8 412 passed, 0 failed, 0 skipped (4 m 10 s, 3 m 38 s, 4 m 23 s, 1 m 14 s, 2 m 1 s, 5 m 22 s, 1 m 37 s) = T0's 8 409 + the 3 cases of the guard.
- `Alundra.Tests` Debug (last build, no skipcopy), same partitions: 8 412 passed, 0 failed (4 m 17 s, 3 m 44 s, 4 m 29 s, 1 m 11 s, 2 m 5 s, 5 m 37 s, 1 m 38 s). It deposited `alundra-project/Alundra.dll` `1c86d39c4d6fa3d8a4eb6f11dc1e5cd28cc950d8` and `Alundra.pdb` `3e693ce3ae790b9a283ce7540a97bff69813f091`;
  `cmp Alundra/bin/Debug/net9.0-windows/Alundra.dll alundra-project/Alundra.dll`: identical.
- The traces of the 389 (`docs/hero-trace-389-*.txt`): rewritten by the runs, `git diff --ignore-cr-at-eol --quiet -- docs/` clean, restored by `git checkout --`, never indexed.

## Outside the repository
- `D:/development/repo/Alundra Remake/`: `data-extracted.bak-ec` (copy of `data-extracted/` before the mirror), `remaster-data-extracted.bak-ec` (previous remaster), `remaster-data-extracted` (the new extraction, 4 536 files).
- `<scratch>/eC-run/` (m0..m3, export logs, `export-T1.log`, `export-1..3.log`, extraction console, diffs, robocopy logs, report copies, part logs `part*.Release.T0/red/green`, `part*.Debug.green`), `<scratch>/eC-dry2/` (dry-run replay).
- Free space on D: 61 GB at the end.

## Not touched, flagged
- `CasaEngineMonogame/`, `MGUI` pointer, `AlundraTools/log.txt`, `tools/Convert-*.ps1`, `tools/Saves/`, `tools/dll-structure/__pycache__/`: untouched, unindexed.
