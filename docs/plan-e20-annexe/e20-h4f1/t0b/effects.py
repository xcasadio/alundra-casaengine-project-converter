"""effects.py - E20.h4f1 plan revision 4.2: the effects of the key's journal against the reservoir of the DLL (`new_fx` of the T0 rows, the slots new at the end of a row).

For each key, up to the line before tc on the three R-EL-9 keys: fx(id, a2, x, y, z) and attach(id, ...) at the row t of the key against the new slots at the row t + 1 of the DLL, the position of a new slot taken back by its force (x - fx, y - fy, z - fz), the Z of an effect 9 in the DLL frame (the key's Z minus one raw unit, ADR-0026).
usage: python -B effects.py KEYDIR OUTDIR"""
import json
import os
import re
import sys
from collections import Counter

KEYS, OUT = sys.argv[1], sys.argv[2]
TC = {"wall_col5": 73, "step_hb1_col5_9": 73, "walk_north_into_wall": 127}
names = []
for f in sorted(os.listdir(KEYS)):
    if f == "water1_cast_pf_seedB.json":
        names.append("cast_seedB")
    elif f.startswith("water1_") and f.endswith("_pf.json"):
        names.append(f[len("water1_"):-len("_pf.json")])

res = Counter()
ex = {}
per_key = {}
for name in names:
    k = json.load(open(os.path.join(KEYS, "water1_cast_pf_seedB.json" if name == "cast_seedB" else "water1_%s_pf.json" % name)))
    d = json.load(open(os.path.join(OUT, name + ".json")))
    kr = {r["t"]: r for r in k["rows"]}
    dr = {r["t"]: r for r in d["rows"]}
    limit = TC.get(name, 10 ** 9)
    last = max(kr)
    for t in sorted(kr):
        if t >= limit or t + 1 not in dr:
            break
        kfx = Counter()
        kids = Counter()
        for e in kr[t]["events"]:
            e = str(e)
            m = re.match(r"fx\(id=(\d+),a2=(-?\d+),x=(-?\d+),y=(-?\d+),z=(-?\d+)\)", e)
            if m:
                i = int(m.group(1))
                if i == 26:
                    continue  # read at the row t by CreatedForTests (cancel), compared by the survey
                kfx[tuple(int(x) for x in m.groups())] += 1
                kids[i] += 1
                continue
            m = re.match(r"attach\(id=(\d+)", e)
            if m:
                kids[int(m.group(1))] += 1
        dfx = Counter()
        dids = Counter()
        for x in dr[t + 1].get("new_fx") or []:
            if x[0] in (0, 26):
                continue
            dids[x[0]] += 1
            dfx[(x[0], x[1], x[2] - x[5], x[3] - x[6], x[4] - x[7] + (1 if x[0] == 9 else 0))] += 1
        for i in set(kids) | set(dids):
            res["ids %d compared rows" % i] += 1
            if kids[i] != dids[i]:
                res["ids %d count differs" % i] += 1
                ex.setdefault("count %d" % i, (name, t, kids[i], dids[i]))
        for key in kfx:
            res["fx%d positions" % key[0]] += kfx[key]
            miss = kfx[key] - dfx.get(key, 0)
            if miss > 0:
                res["fx%d position differs" % key[0]] += miss
                ex.setdefault("pos %d" % key[0], (name, t, key, sorted(dfx)[:4]))
for k2 in sorted(res):
    print("%-34s %d" % (k2, res[k2]))
for k2 in sorted(ex):
    print(k2, ex[k2])
