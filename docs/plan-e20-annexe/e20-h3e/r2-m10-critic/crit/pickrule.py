"""pickrule.py - critic: test the AABB pickup rule read in 0x8007C174 (state 1) on every key table: predicted first gain tick vs the tick the money rises.
hero box (hx-10, hy-7, hz) size (21,15,32) ; child box (cx-6, cy-4, cz) size (12,8,8) ; the child box is the one stored at the END of the previous tick, the hero's the current one (tested both ways)."""
import sys, glob, os
def load(fn):
    rows = []
    for line in open(fn):
        if line.startswith('#') or line.startswith('t\t'):
            continue
        f = line.rstrip('\n').split('\t')
        rows.append(f)
    return rows
def fl(v):
    return None if v == '-' else float(v)
def axis(d, hs, cs):
    return d < hs if d >= 0 else -d < cs
def overlap(hx, hy, hz, cx, cy, cz):
    return (axis((cx - 6) - (hx - 10), 21, 12) and axis((cy - 4) - (hy - 7), 15, 8) and axis(cz - hz, 32, 8))
tot = 0; ok = 0
for fn in sorted(glob.glob(sys.argv[1] + '/dep_*.tsv')):
    rows = load(fn)
    t = [int(r[0]) for r in rows]
    money = [int(r[8]) for r in rows]
    hx = [fl(r[2]) for r in rows]; hy = [fl(r[3]) for r in rows]; hz = [fl(r[4]) for r in rows]
    cst = [int(r[16]) for r in rows]
    cx = [fl(r[17]) for r in rows]; cy = [fl(r[18]) for r in rows]; cz = [fl(r[19]) for r in rows]
    actual = next((i for i in range(1, len(rows)) if money[i] != money[i - 1]), None)
    # predicted: first tick i where the child existed at tick i-1 in status 2 and its box (end of i-1) overlaps the hero box (end of i ; or end of i-1)
    pred_cur = None; pred_prev = None
    for i in range(1, len(rows)):
        if cst[i - 1] == 2 and cx[i - 1] is not None:
            if pred_cur is None and overlap(hx[i], hy[i], hz[i], cx[i - 1], cy[i - 1], cz[i - 1]): pred_cur = i
            if pred_prev is None and overlap(hx[i - 1], hy[i - 1], hz[i - 1], cx[i - 1], cy[i - 1], cz[i - 1]): pred_prev = i
    tot += 1
    good = (actual == pred_cur)
    ok += good
    print('%-26s actual gain row %s (t=%s)  predicted(hero current) %s  predicted(hero prev) %s  %s' % (os.path.basename(fn), actual, t[actual] if actual else None, pred_cur, pred_prev, 'OK' if good else '<<<<<< MISMATCH'))
print(ok, '/', tot)
