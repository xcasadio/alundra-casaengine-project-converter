"""Read-only prediction of the E20.eC export diff (nothing is written outside the scratchpad).

usage: python -I predict_export.py <project-dir> <data-extracted> <new-extraction> <out-tsv>

For every map: the project .tmj must be a byte copy of data-extracted/data/tiled/map_N.tmj (checked), so its predicted new
bytes are the new extraction's map_N.tmj. The project .tileMap is predicted by renaming the map custom property key
('    "C": "7",' -> '    "DustEffectId": "7",', exactly once, the value is kept). Prints the paths, sizes and predicted SHA-1 into <out-tsv>.
Also: every other file under Maps/ is listed (a count), and no DustEffectId may exist yet.
"""
import hashlib
import os
import re
import sys

project, old_root, new_root, out_tsv = sys.argv[1:5]
maps_dir = os.path.join(project, "Maps")
rows = []
not_copy = []
bad_tilemap = []
other_files = []
already = []
n_tmj = n_tilemap = 0
tmj_name = re.compile(r"-(\d+)\.tmj$")
# the key is on its own line, indented by 4, value a quoted integer
key_re = re.compile(rb'(?m)^(    )"C": "(\d+)"(,?)(\r?)$')
for dirpath, _dirs, files in os.walk(maps_dir):
    for name in files:
        full = os.path.join(dirpath, name)
        rel = os.path.relpath(full, project).replace(os.sep, "/")
        if name.endswith(".tmj"):
            m = tmj_name.search(name)
            n = int(m.group(1))
            cur = open(full, "rb").read()
            src_old = open(f"{old_root}/data/tiled/map_{n}.tmj", "rb").read()
            src_new = open(f"{new_root}/data/tiled/map_{n}.tmj", "rb").read()
            if cur != src_old:
                not_copy.append(rel)
            if b"DustEffectId" in cur:
                already.append(rel)
            n_tmj += 1
            rows.append((rel, len(cur), len(src_new), hashlib.sha1(cur).hexdigest(), hashlib.sha1(src_new).hexdigest()))
        elif name.endswith(".tileMap"):
            cur = open(full, "rb").read()
            if b"DustEffectId" in cur:
                already.append(rel)
            found = key_re.findall(cur)
            if len(found) != 1:
                bad_tilemap.append((rel, len(found)))
                continue
            new = key_re.sub(lambda mm: mm.group(1) + b'"DustEffectId": "' + mm.group(2) + b'"' + mm.group(3) + mm.group(4), cur)
            n_tilemap += 1
            rows.append((rel, len(cur), len(new), hashlib.sha1(cur).hexdigest(), hashlib.sha1(new).hexdigest()))
        else:
            other_files.append(rel)
rows.sort()
with open(out_tsv, "w", encoding="utf-8", newline="\n") as f:
    f.write("path\told_size\tnew_size\told_sha1\tnew_sha1\n")
    for r in rows:
        f.write("\t".join(str(x) for x in r) + "\n")
print("tmj:", n_tmj, "tileMap:", n_tilemap, "rows:", len(rows))
print("project .tmj not a byte copy of the old source:", len(not_copy), not_copy[:3])
print("tileMap without exactly one line '    \"C\": \"n\",':", len(bad_tilemap), bad_tilemap[:3])
print("files already carrying DustEffectId:", len(already))
print("other files under Maps/ (untouched):", len(other_files))
print("size delta total (bytes):", sum(r[2] - r[1] for r in rows))
print("distinct per-file size deltas:", sorted({r[2] - r[1] for r in rows}))
