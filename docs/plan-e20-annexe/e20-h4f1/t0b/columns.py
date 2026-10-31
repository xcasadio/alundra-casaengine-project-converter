"""columns.py - E20.h4f1 plan revision 4.2: two measures on the DLL rows of T0 (`probes/H4f1T0ProbeTests.cs.txt`, outputs not filed: rerun with H4F1_OUT), read-only, no code.

(1) the current animation: for every orb of every key, from the row S + 2 on, does anim_c of the DLL at the row t equal anim_c of the key at the row t - 1 (S the first row of the orb in its case)?
(2) the events: per tick, the key's full journal against the DLL's journal plus its `new_fx` (the reservoir), the effects 14 of the heal read one tick later: what differs, by family.
usage: python -B columns.py KEYDIR OUTDIR"""
import json
import os
import re
import sys
from collections import Counter

KEYS, OUT = sys.argv[1], sys.argv[2]
RELEL9 = {"wall_col5", "step_hb1_col5_9", "walk_north_into_wall"}
TC = {"wall_col5": 73, "step_hb1_col5_9": 73, "walk_north_into_wall": 127}


def keyfile(name):
    return os.path.join(KEYS, "water1_cast_pf_seedB.json" if name == "cast_seedB" else "water1_%s_pf.json" % name)


names = []
for f in sorted(os.listdir(KEYS)):
    if f == "water1_cast_pf_seedB.json":
        names.append("cast_seedB")
    elif f.startswith("water1_") and f.endswith("_pf.json"):
        names.append(f[len("water1_"):-len("_pf.json")])

tot_a = Counter()
bad_a = Counter()
ex_a = {}
fam = Counter()
ex_e = {}
for name in names:
    k = json.load(open(keyfile(name)))
    d = json.load(open(os.path.join(OUT, name + ".json")))
    kr = {r["t"]: r for r in k["rows"]}
    dr = {r["t"]: r for r in d["rows"]}
    limit = TC.get(name, 10 ** 9)
    birth = {}
    for t in sorted(kr):
        if t >= limit:
            break
        ko = {s: e for s, e in kr[t]["ents"].items() if e.get("type") == 19}
        po = {s: e for s, e in kr[t - 1]["ents"].items() if e.get("type") == 19} if t - 1 in kr else {}
        dro = {s: e for s, e in dr[t]["ents"].items() if e.get("type") == 19}
        for s in ko:
            if s not in po:
                birth[s] = t
        for s in dro:
            if s in po and s in birth and t >= birth[s] + 2:
                st = "s%d" % dro[s]["status"]
                tot_a[st] += 1
                if dro[s]["anim_c"] != po[s]["anim_c"]:
                    bad_a[st] += 1
                    ex_a.setdefault(st, (name, t, s, dro[s]["anim_c"], po[s]["anim_c"]))
    for t in sorted(kr):
        if t >= limit:
            break
        ke = [str(x) for x in kr[t]["events"]]
        de = [str(x) for x in dr[t]["events"]]
        nf = dr[t].get("new_fx") or []
        for e in ke:
            m = re.match(r"fx\(id=(\d+)", e)
            key = "fx%s" % m.group(1) if m else e.split("(")[0]
            fam["key " + key] += 1
        for e in de:
            m = re.match(r"fx\((\d+)", e)
            key = "fx%s" % m.group(1) if m else e.split("(")[0]
            fam["dll " + key] += 1
        for e in nf:
            fam["dll new_fx"] += 1
            ex_e.setdefault("new_fx", (name, t, e))


print("anim_c(t) DLL == anim_c(t-1) key, rows S+2 on, per DLL status:")
for st in sorted(tot_a):
    print("  status", st, "compared", tot_a[st], "differ", bad_a[st], "first", ex_a.get(st))
print("events by family:")
for f2 in sorted(fam):
    print("  %-22s %d" % (f2, fam[f2]))
print(ex_e)
