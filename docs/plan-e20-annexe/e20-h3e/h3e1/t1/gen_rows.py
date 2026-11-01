#!/usr/bin/env python3
"""E20.h3e1 T1: writes the C# data block (the expected rows) of Alundra.Tests/Arcs/BombRockMap10ArcTests.cs
from the SEEDED keys of E20.h3e0b (docs/plan-e20-annexe/e20-h3e/h3e0b/keys/m10 and m10-reload, K = 245; revision 1.3 of the plan). The ticks are chosen here from the
plan (the table of T0a (b), t0/table_b.md); every value is the key's own text; nothing comes from a run of the DLL.
usage: gen_rows.py <h3e dir> > block.cs.txt
"""
import re
import sys

H3E = sys.argv[1]
KA = H3E + "/h3e0b/keys/m10/"
KX = H3E + "/h3e0b/keys/m10/"
KR = H3E + "/h3e0b/keys/m10-reload/"
WATCH = {"2B", "62", "95", "4B", "8E", "8F", "8B", "5B", "5E", "8D", "59"}


def load(fn, base=None):
    rows = {}
    cols = None
    for line in open((base or (KR if fn.startswith("reload_") else KA)) + fn, encoding="utf-8"):
        line = line.rstrip("\n")
        if line.startswith("#"):
            continue
        if line.startswith("t\t"):
            cols = line.split("\t")
            continue
        v = line.split("\t")
        rows[int(v[0])] = dict(zip(cols, v))
    return rows


def first(rows, pred):
    for t in sorted(rows):
        if pred(rows[t]):
            return t
    raise SystemExit("not found")


def fmt(rows, t, birth):
    r = rows[t]
    ops = ",".join(o for o in r["ops"].split(",") if o in WATCH) if r["ops"] != "." else "."
    ops = ops or "."
    cgr = "-" if r["cst"] == "0" else ("x" if t == birth else r["cgr"])
    return "|".join([str(t), r["hx"], r["hy"], r["hz"], r["hp"], r["money"], r["bst"], r["bx"], r["by"], r["bz"], r["res"], ops, r["bpc"],
                     r["cst"], r["cx"], r["cy"], r["cz"], cgr, r["sway"]])


def arc(name, fn, extra):
    rows = load(fn)
    k = first(rows, lambda r: r["bst"] == "3")
    vu = first(rows, lambda r: "8E" in r["ops"].split(","))
    birth = first(rows, lambda r: r["cst"] != "0")
    ts = set(extra(k, vu))
    out = ["    // %s: %s, K = %d, vu = %d, one row per tick listed (the line of a key is t + 2)." % (name, fn, k, vu)]
    out.append("    private static readonly string[] %sRows =" % name)
    out.append("    [")
    for t in sorted(ts):
        out.append('        "%s",' % fmt(rows, t, birth))
    out.append("    ];")
    out.append("")
    return out, k, vu


def window(k, vu):
    return list(range(vu - 1, vu + 56))


data = []
for name, fn, ex in [
    ("R2a", "dep_wa_east_156.tsv", lambda k, vu: [1, 2, 3, 4, 73, k, 395] + window(k, vu)),
    ("R2b", "dep_wa_east_163.tsv", lambda k, vu: [1, 2, 3, 4, 73, k, 395] + window(k, vu)),
    ("R2c", "dep_wa_north_492.tsv", lambda k, vu: [1, 2, 3, 4, 73, k, 395] + window(k, vu)),
    ("R3a", "dep_north_492.tsv", lambda k, vu: [1, 2, 3, 4, k, vu - 1, vu, vu + 1] + list(range(vu + 24, 313))),
    ("R3b", "dep_wb_east_156.tsv", lambda k, vu: [1, 2, 3, 4, 73, k] + window(k, vu) + list(range(326, 355))),
    ("R4b", "dep_east_150.tsv", lambda k, vu: [1, 2, 3, 4, 50, 73, k, 395] + list(range(k + 49, k + 58))),
    ("R4c", "dep_reb_198.tsv", lambda k, vu: [1, 2, 3, 4, 50, 76, k, 395]),
    ("R5", "reload_nopick_reload_phase2.tsv", lambda k, vu: [1, 2, 3, 4, 73, k] + window(k, vu) + list(range(325, 354))),
    ("H1", "dep_east_176.tsv", lambda k, vu: [1, 2, 3, 4, 50, 72, k, 395] + window(k, vu)),
]:
    if name == "R4b" or name == "R4c":
        # no vu in these keys
        rows = load(fn)
        k = first(rows, lambda r: r["bst"] == "3")
        ts = sorted(set(ex(k, 0)))
        out = ["    // %s: %s, K = %d, one row per tick listed (the line of a key is t + 2)." % (name, fn, k), "    private static readonly string[] %sRows =" % name, "    ["]
        for t in ts:
            out.append('        "%s",' % fmt(rows, t, -1))
        out += ["    ];", ""]
        data += out
    else:
        out, k, vu = arc(name, fn, ex)
        data += out

# (r1) the block, block_first_ticks.txt lines 3-32: t|status|z|pc|Result|ops
data.append("    // R1: h3e0b/keys/m10/block_first_ticks.txt lines 3-32 (t, status, z, pc offset, Result, opcodes run).")
data.append("    private static readonly string[] R1Rows =")
data.append("    [")
for line in open(KX + "block_first_ticks.txt", encoding="utf-8"):
    m = re.match(r"t(\d+)\s+status (\d+)\s+z ([\-\d.]+)\s+pc offset\s+(\d+)\s+flags \S+\s+Result (\d+)\s+opcodes run by the program: (\S+)", line)
    if m:
        t, st, z, pc, res, ops = m.groups()
        data.append('        "%d|%s|%s|%s|%s|%s",' % (int(t), st, z, pc, res, ops if ops != "-" else "."))
data.append("    ];")
data.append("")

# (r4a) the sword: t|box_on|attr|x|y|z|w|d|h|Result
data.append("    // R4a: h3e0b/keys/m10/sword_north_252_480.txt lines 3-26 (t, box_on, attribute, stored box x y z +w +d +h, program Result).")
data.append("    private static readonly string[] R4aRows =")
data.append("    [")
for line in open(KA + "sword_north_252_480.txt", encoding="utf-8"):
    m = re.match(r"t(\d+) hero anim \d+\s+box_on (yes|no) attack_ptr \S+ attr (\d+) stored box x ([\-\d.]+) y ([\-\d.]+) z ([\-\d.]+)\s+\+w ([\-\d.]+) \+d ([\-\d.]+) \+h ([\-\d.]+) \| program Result (\d+)", line)
    if m:
        t, on, attr, x, y, z, w, d, h, res = m.groups()
        data.append('        "%d|%s|%s|%s|%s|%s|%s|%s|%s|%s",' % (int(t), on, attr, x, y, z, w, d, h, res))
data.append("    ];")
print("\n".join(data))
