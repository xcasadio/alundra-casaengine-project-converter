"""The keys of the rock, unseeded (A) against seeded (B), on the time axis of K: B at K_B + n against A at K_A + n, every column but t and K. usage: cmp_k.py ADIR BDIR"""
import csv
import os
import sys

A, B = sys.argv[1], sys.argv[2]


def read(p):
    rows = list(csv.reader(open(p, encoding="utf-8"), delimiter="\t"))
    return rows[1], rows[2:]


names = sorted(f[4:-4] for f in os.listdir(B) if f.startswith("dep_") and f.endswith(".tsv"))
for n in names:
    ha, ra = read(os.path.join(A, "dep_%s.tsv" % n))
    hb, rb = read(os.path.join(B, "dep_%s.tsv" % n))
    ka = next(int(r[0]) for r in ra if r[1] == "0")
    kb = next(int(r[0]) for r in rb if r[1] == "0")
    da = {int(r[0]) - ka: r for r in ra}
    db = {int(r[0]) - kb: r for r in rb}
    diffs = {}
    pre = {}
    for k in sorted(set(da) & set(db)):
        for c in range(2, len(ha)):
            if da[k][c] != db[k][c]:
                (diffs if k >= 0 else pre).setdefault(ha[c], []).append(k)
    # columns before K compared on the absolute tick
    ab = {}
    ta = {int(r[0]): r for r in ra}
    tb = {int(r[0]): r for r in rb}
    for t in sorted(set(ta) & set(tb)):
        if t >= kb:
            break
        for c in range(2, len(ha)):
            if ta[t][c] != tb[t][c]:
                ab.setdefault(ha[c], []).append(t)
    print("%-14s K %d>%d after K diffs: %s" % (n, ka, kb, {k: (v[0], v[-1], len(v)) for k, v in diffs.items()}))
    print("    before K on the absolute tick: %s" % {k: (v[0], v[-1], len(v)) for k, v in ab.items()})
