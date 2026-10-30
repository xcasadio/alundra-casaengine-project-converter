"""Critic: independent prediction of the full export (read-only). Re-derives, from the CURRENT project and data-extracted, the 966 expected new files
(not from the dry-run scripts), and compares with the dry-run's predicted_export_changes.tsv. Optionally compares the new .tmj with a fresh extraction.

usage: python -I critic_predict.py <project> <data-extracted> <tsv> [<fresh-extract-root>]
"""
import hashlib
import os
import re
import sys

project, old_root, tsv = sys.argv[1:4]
fresh = sys.argv[4] if len(sys.argv) > 4 else None

tmj_by_n = {}
tile_by_n = {}
for dirpath, dirnames, filenames in os.walk(os.path.join(project, "Maps")):
    for name in filenames:
        full = os.path.join(dirpath, name)
        rel = os.path.relpath(full, project).replace(os.sep, "/")
        m = re.search(r"-(\d+)/tilemap/[^/]+\.(tmj|tileMap)$", rel)
        if not m:
            continue
        n = int(m.group(1))
        (tmj_by_n if m.group(2) == "tmj" else tile_by_n).setdefault(n, []).append(rel)

print("project tmj:", sum(len(v) for v in tmj_by_n.values()), "distinct N:", len(tmj_by_n), "tileMap:", sum(len(v) for v in tile_by_n.values()), "distinct N:", len(tile_by_n))
assert all(len(v) == 1 for v in tmj_by_n.values()) and all(len(v) == 1 for v in tile_by_n.values())
assert sorted(tmj_by_n) == list(range(483)) and sorted(tile_by_n) == list(range(483))

pred = {}
bad = []
for n in range(483):
    # tmj
    rel = tmj_by_n[n][0]
    cur = open(os.path.join(project, rel), "rb").read()
    src = open(os.path.join(old_root, "data", "tiled", "map_%d.tmj" % n), "rb").read()
    if cur != src:
        bad.append(("tmj not a copy of source", n))
    old = b'"name": "C"'
    if cur.count(old) != 1:
        bad.append(("tmj C count", n, cur.count(old)))
    new = cur.replace(old, b'"name": "DustEffectId"')
    pred[rel] = (len(cur), len(new), hashlib.sha1(cur).hexdigest(), hashlib.sha1(new).hexdigest())
    if fresh:
        fb = open(os.path.join(fresh, "data", "tiled", "map_%d.tmj" % n), "rb").read()
        if fb != new:
            bad.append(("fresh extraction tmj != predicted new", n))
    # tileMap
    rel = tile_by_n[n][0]
    cur = open(os.path.join(project, rel), "rb").read()
    pat = re.compile(rb'(\r?\n    )"C"(: "\d+",)')
    ms = pat.findall(cur)
    if len(ms) != 1:
        bad.append(("tileMap C line count", n, len(ms)))
    new = pat.sub(rb'\1"DustEffectId"\2', cur)
    pred[rel] = (len(cur), len(new), hashlib.sha1(cur).hexdigest(), hashlib.sha1(new).hexdigest())

print("predicted rows:", len(pred), "problems:", len(bad), bad[:5])
rows = {}
with open(tsv, encoding="utf-8") as f:
    next(f)
    for line in f:
        p, os_, ns, oh, nh = line.rstrip("\n").split("\t")
        rows[p] = (int(os_), int(ns), oh, nh)
print("tsv rows:", len(rows), "same path set:", set(rows) == set(pred))
diff = [p for p in pred if rows.get(p) != pred[p]]
print("rows that differ between my prediction and the dry-run tsv:", len(diff), diff[:3])
print("sum old", sum(v[0] for v in pred.values()), "sum new", sum(v[1] for v in pred.values()), "delta", sum(v[1] - v[0] for v in pred.values()))
print("distinct per-file deltas:", sorted({v[1] - v[0] for v in pred.values()}))
