"""Checks the dry-run extraction against data-extracted/ (read-only) - E20.eC (property "C" -> "DustEffectId").

Usage: python -I verify_extraction_diff.py <diff-file> <new-root> <old-root>
Every line of the diff must be 'Files <new>/data/tiled/map_N.tmj and <old>/data/tiled/map_N.tmj differ',
for N in 0..482 exactly once, and the new file must equal the old one once the property name is put back.
Also prints the value distribution of the property, the number of '"name": "C"' in the old files and the size delta.
"""
import collections
import re
import sys

diff_file, new_root, old_root = sys.argv[1:4]
pat = re.compile(r"^Files (.+) and (.+) differ$")
seen = []
other = []
for line in open(diff_file, encoding="utf-8", errors="replace"):
    line = line.rstrip("\r\n")
    m = pat.match(line)
    if not m:
        other.append(line)
        continue
    new_path, old_path = m.group(1).strip("'"), m.group(2).strip("'")
    mm = re.search(r"data/tiled/map_(\d+)\.tmj$", new_path.replace("\\", "/"))
    if not mm:
        other.append(line)
        continue
    seen.append(int(mm.group(1)))

print("diff lines:", len(seen) + len(other))
print("tmj lines:", len(seen), "distinct:", len(set(seen)), "min/max:", min(seen), max(seen))
print("missing from 0..482:", sorted(set(range(483)) - set(seen)))
print("other lines:", len(other))
for o in other[:10]:
    print("  OTHER:", o)

OLD = b'"name": "C"'
NEW = b'"name": "DustEffectId"'
bad = 0
delta_total = 0
deltas = collections.Counter()
for n in sorted(set(seen)):
    a = open(f"{new_root}/data/tiled/map_{n}.tmj", "rb").read()
    b = open(f"{old_root}/data/tiled/map_{n}.tmj", "rb").read()
    cnt_new = a.count(NEW)
    cnt_old = b.count(OLD)
    cnt_c_in_new = a.count(OLD)
    cnt_dust_in_old = b.count(b"DustEffectId")
    back = a.replace(NEW, OLD)
    ok = back == b and cnt_new == 1 and cnt_old == 1 and cnt_c_in_new == 0 and cnt_dust_in_old == 0
    delta_total += len(a) - len(b)
    deltas[len(a) - len(b)] += 1
    if not ok:
        bad += 1
        print("MISMATCH map", n, cnt_new, cnt_old, cnt_c_in_new, cnt_dust_in_old, len(a), len(b))
print("maps whose only difference is the renamed property:", len(set(seen)) - bad, "of", len(set(seen)))
print("total size delta bytes:", delta_total, "per-file deltas:", dict(deltas))
vals_new = collections.Counter()
vals_old = collections.Counter()
for n in range(483):
    a = open(f"{new_root}/data/tiled/map_{n}.tmj", "rb").read()
    b = open(f"{old_root}/data/tiled/map_{n}.tmj", "rb").read()
    m = re.search(rb'"name": "DustEffectId",\s*"type": "int",\s*"value": (\d+)', a)
    vals_new[m.group(1) if m else None] += 1
    m = re.search(rb'"name": "C",\s*"type": "int",\s*"value": (\d+)', b)
    vals_old[m.group(1) if m else None] += 1
print("values of DustEffectId over 483 maps (new):", dict(vals_new))
print("values of C over 483 maps (old):", dict(vals_old))
