"""The keys of the rock, unseeded (A) against seeded (R-EL-1): per departure, the rows and the first tick each column differs, then the shift of the same row of A one tick earlier. usage: cmp_seed.py ADIR BDIR"""
import csv
import os
import sys

A, B = sys.argv[1], sys.argv[2]


def read(p):
    rows = list(csv.reader(open(p, encoding="utf-8"), delimiter="\t"))
    return rows[1], rows[2:]


names = sorted(f[4:-4] for f in os.listdir(B) if f.startswith("dep_") and f.endswith(".tsv"))
print("header:", read(os.path.join(B, "dep_%s.tsv" % names[0]))[0])
for n in names:
    ha, ra = read(os.path.join(A, "dep_%s.tsv" % n))
    hb, rb = read(os.path.join(B, "dep_%s.tsv" % n))
    assert ha == hb, n
    first = {}
    for i, (x, y) in enumerate(zip(ra, rb)):
        for c, (u, v) in enumerate(zip(x, y)):
            if u != v and ha[c] not in first:
                first[ha[c]] = (x[0], u, v)
    # the same with a shift of one row: every column of B at t against A at t + 1
    shifted = {}
    for x, y in zip(ra[1:], rb):
        for c in range(1, len(ha)):
            if x[c] != y[c] and ha[c] not in shifted:
                shifted[ha[c]] = (y[0], x[c], y[c])
    print("%-16s rows %d/%d differing columns %d: %s" % (n, len(ra), len(rb), len(first), ", ".join("%s@%s(%s>%s)" % (k, v[0], v[1], v[2]) for k, v in list(first.items())[:9])))
    print("   shift+1 differing columns %d: %s" % (len(shifted), ", ".join("%s@%s(%s>%s)" % (k, v[0], v[1], v[2]) for k, v in list(shifted.items())[:7])))
