# E20.eC: the map header byte 0xA exported as `DustEffectId` (plan `docs/plan-e20-heros.md` section 1.27b)

Provenance: read-only preparation of 2026-10-27 at parent HEAD `6db0e710` and analyser `d687972`, with a complete dry run and a fresh
critic that redid the extraction and recomputed the prediction (session scratchpad `eC-dry/` and `eC-dry-critic/`; nothing written in the
repository, the remaster or `data-extracted/`). Committed by T0, before any change. `SHA1SUMS.txt` lists the files.

From `eC-dry/`: `reports-all.md` (the three reports of the session verbatim; the first, `review:g1d-r1`, is another unit's verdict and is
not about E20.eC; `dryrun:dustid` is the preparation; `critic:dustid` is its critique), `dry_run.sh`, `edit_doc.py`,
`doc_head_blob.md` (the HEAD blob of `AlundraTools/docs/datas-bin-structure.md`, input of `edit_doc.py`), `verify_extraction_diff.py`,
`predict_export.py`, `make_lists.py`, `manifest.py`, `diff_manifests.py`, `expected_extract_changes.txt` (483 `M data/tiled/map_N.tmj`
lines), `predicted_export_changes.tsv` (header + 966 rows, +11 bytes each), `predicted_export_paths.txt`,
`predicted_manifest_without_report.txt` (24 103 lines, SHA-1 `5d3dc03a`), the outputs of the scripts (`make_lists_output.txt`,
`predict_output.txt`, `verify_output.txt`, `manifest_now_output.txt`, `predicted_manifest_output.txt`, `doc_blob_edit_output.txt`),
`crosscheck_eR_vs_eC.txt`, `extract_stdout_dry_run.log` (scratch name `extract-stdout.log`, the console reference for T3).

From `eC-dry-critic/`: `rename_exporter.py`, `critic_predict.py` and `critic_predict_output.txt` (independent recomputation, 0 difference over
966 rows), `critic_run.sh`, `extract_stdout_critic.log` (scratch name `extract-stdout2.log`).

Left aside on purpose: `dry/` (the archived analyser copy), `run/`, `extract-new/` and `extract-new2/` (4 GB extractions), the build logs,
`baseline_manifest_without_report.txt` and `m_T0_baseline.txt` (2.4 MB each, derivable with `manifest.py`), the edited-blob copies and the
`diff-*` listings (the 483-line set is `expected_extract_changes.txt`).

`dry_run.sh`: `S` is an absolute scratch path; rerun it from a copy whose `S` points to a new empty folder that also holds `edit_doc.py` and
`doc_head_blob.md`. Line endings: files written on Windows may carry CRLF in the working copy, git stores LF (`core.autocrlf=true`);
compare with line endings normalised.
