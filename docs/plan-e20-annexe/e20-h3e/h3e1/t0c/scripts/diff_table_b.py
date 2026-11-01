"""diff_table_b.py - E20.h3e1 T0c: the old table (b) of T0a (K=246) against the new one (K=245), line by line.
usage: python -B diff_table_b.py OLD_TABLE NEW_TABLE > diff.md
Rule of the revision 1.3 (h3e0b/disc/cmp_k.txt), applied to every row, a row off the rule is printed OFF THE RULE and is a STOP:
  - a row at or after K (K+ >= 0 in the old table): the new tick is the old one minus 1, K+ and every value equal;
  - a row before K: the same absolute tick, every value equal but the bomb status at tick 4 (1 -> 2), K+ one more;
  - the return of (r3b) (absolute tick 326 -> K+80 becomes K+81) and its gain (tick 354, K+108 becomes K+109): same tick, same values;
  - the rows 'every tick t = 1..396' become 1..395;
  - the rows of (r4d)/(r5): the text of the old row after K=246 -> 245 and tN -> tN-1 (the K+ offsets unchanged);
  - the rows of (r1), (g1), (g2), (g5), (r4a): the same text.
"""
import re
import sys

sys.stdout.reconfigure(encoding='utf-8')
old = open(sys.argv[1], encoding='utf-8').read().split('\n')
new = open(sys.argv[2], encoding='utf-8').read().split('\n')


def rows(lines):
    out = []
    for l in lines:
        if l.startswith('| (') and not l.startswith('| arc'):
            body = l.strip()[2:-2]
            head = body.split(' | ', 4)
            if len(head) == 5 and re.fullmatch(r'\d+|\d+\.\.\d+', head[2]) and re.fullmatch(r'-|K[+-]\d+', head[3]) and ' | ' in head[4]:
                val, cite = head[4].rsplit(' | ', 1)
                out.append([head[0], head[1], head[2], head[3], val, cite])
            else:
                arc, rest = body.split(' | ', 1)
                mid, cite = rest.rsplit(' | ', 1)
                out.append([arc, mid, cite])
    return out


O, N = rows(old), rows(new)
res = []
bad = 0
moved = same = 0
res.append('# T0c - the table (b), the old value against the new one, row by row\n')
res.append('Old: `../t0/table_b.md` (K = 246, the keys of `r2-m10/keys/A`). New: `table_b.md` (K = 245, the keys of `../../h3e0b/keys/m10` and `m10-reload`). Rule of the revision 1.3: K = 245; what follows K keeps its distance to K, so its absolute tick drops by one; before K nothing moves but the bomb status at tick 4 (1 -> 2); the arcs stop at tick 395; the return of (r3b) is posed at the absolute ticks 326 to 370, so it keeps its gain at tick 354 (K + 109); that of (r5) follows K (K + 80, tick 325), its gain stays at K + 108.\n')
res.append('A row marked `OFF THE RULE` is a STOP. Count at the end.\n')
res.append('| # | arc | assertion | old t | old K+ | new t | new K+ | verdict | old value | new value |')
res.append('|---|---|---|---|---|---|---|---|---|---|')
if len(O) != len(N):
    print('STOP: the tables do not have the same number of rows', len(O), len(N))
    sys.exit(1)


def val_of(r):
    # rows with t and K+: [arc, what, t, K+, value, cite]; rows (g)/(r1)/(r4)/(r5): [arc, what, cite] or [arc, what, t, cite]
    return r


for i, (o, n) in enumerate(zip(O, N), start=1):
    arc = o[0]
    if len(o) == 6 and len(n) == 6:
        _, what, ot, ok, ov, oc = o
        _, nwhat, nt, nk, nv, nc = n
        assert what.replace('t = 1..396', 't = 1..395') == nwhat, (what, nwhat)
        if '..' in ot:
            v = 'OK: t = 1..396 becomes 1..395' if (ot == '1..396' and nt == '1..395' and ov == nv) else 'OFF THE RULE'
            vals = (ov, nv)
        else:
            ot_i, nt_i = int(ot), int(nt)
            okk = int(ok[1:]) if ok != '-' else None
            nkk = int(nk[1:]) if nk != '-' else None
            ov2 = ov.replace('st 1 |', 'st 2 |', 1) if (arc, ot_i) in (('(r2a)', 4), ('(r2b)', 4), ('(r2c)', 4), ('(r3a)', 4), ('(h1)', 4)) else ov
            if arc == '(r3b)' and ot_i in (326, 354):
                good = nt_i == ot_i and nkk == okk + 1 and nv == ov
                v = 'OK: absolute tick kept (the pad), K+ %d -> %d' % (okk, nkk) if good else 'OFF THE RULE'
            elif okk >= 0:
                good = nt_i == ot_i - 1 and nkk == okk and nv == ov
                v = 'OK: after K, tick -1, K+ and values equal' if good else 'OFF THE RULE'
            else:
                if ov2 != ov:
                    change = 'bomb status at its birth 1 -> 2'
                else:
                    change = 'nothing'
                good = nt_i == ot_i and nkk == okk + 1 and nv == ov2
                v = ('OK: before K, same tick, K+ %d -> %d, change: %s' % (okk, nkk, change)) if good else 'OFF THE RULE'
            vals = (ov, nv)
        if v.startswith('OFF'):
            bad += 1
        elif nt != ot:
            moved += 1
        else:
            same += 1
        res.append('| %d | %s | %s | %s | %s | %s | %s | %s | %s | %s |' % (i, arc, what.replace('|', '/'), ot, ok, nt, nk, v, ov.replace('|', '/'), nv.replace('|', '/')))
    else:
        # rows without a K+ column: compare the text, with the K=246 -> 245 and tN -> tN-1 transformation for (r4d)/(r5)
        ot = o[1]
        nt = n[1]
        oc, nc = o[-1], n[-1]
        tr = ot.replace('K=246', 'K=245')
        tr = re.sub(r'\bt(\d{3})\b', lambda m: 't%d' % (int(m.group(1)) - 1), tr)
        if arc in ('(r4d)', '(r5)') and 'K=24' in ot:
            # the phase 2 without reload already said K=245, and a tick of it (t2) is below K
            tr2 = ot.replace('K=246', 'K=245')
            tr2 = re.sub(r'\bt(\d{3})\b', lambda m: 't%d' % (int(m.group(1)) - 1), tr2)
            good = (tr2 == nt)
            v = 'OK: K=246 -> 245, tN -> tN-1, offsets equal' if good and ot != nt else ('OK: equal' if ot == nt else 'OFF THE RULE')
        elif arc == '(r5)' and 'line by line' in ot:
            v = 'REPLACED (revision 1.3): the equality with dep_wb_east_156.tsv is replaced by the comparison with the old phase 2 on the axis of K (cmp_phase2.md)'
            good = True
        elif ot == nt and oc == nc:
            v = 'OK: equal'
            good = True
        else:
            v = 'OFF THE RULE'
            good = False
        if not good:
            bad += 1
        elif ot != nt:
            moved += 1
        else:
            same += 1
        res.append('| %d | %s | (text row) | - | - | - | - | %s | %s (%s) | %s (%s) |' % (i, arc, v, ot.replace('|', '/'), oc, nt.replace('|', '/'), nc))
res.append('')
res.append('Rows compared: %d ; moved by the rule: %d ; unchanged: %d ; OFF THE RULE: %d' % (len(O), moved, same, bad))
print('\n'.join(res))
sys.exit(1 if bad else 0)
