"""cmp_phase2.py - E20.h3e1 T0c (r5): the phase 2 of the reload, seeded (NEW) against the old one (OLD) on the axis of K, then NEW against dep_wb_east_156.tsv (NEW).
usage: python -B cmp_phase2.py OLD_PHASE2 NEW_PHASE2 NEW_WB_EAST_156
"""
import csv
import sys

sys.stdout.reconfigure(encoding='utf-8')


def read(p):
    rows = list(csv.reader(open(p, encoding='utf-8'), delimiter='\t'))
    return rows[0][0], rows[1], rows[2:]


oc, oh, orow = read(sys.argv[1])
nc, nh, nrow = read(sys.argv[2])
wc, wh, wrow = read(sys.argv[3])
assert oh == nh == wh
print('# T0c (r5) - the phase 2 of the reload on the axis of K\n')
print('old: `%s` (%d rows) ; header: %s' % (sys.argv[1], len(orow), oc))
print('new: `%s` (%d rows) ; header: %s' % (sys.argv[2], len(nrow), nc))
ko = next(int(r[0]) for r in orow if r[1] == '0')
kn = next(int(r[0]) for r in nrow if r[1] == '0')
print('K: old %d, new %d\n' % (ko, kn))
O = {int(r[0]): r for r in orow}
N = {int(r[0]): r for r in nrow}
bad = []
n_cmp = 0
for t in range(1, kn):  # before K, on the absolute tick
    for c in range(2, len(oh)):
        n_cmp += 1
        if O[t][c] != N[t][c]:
            bad.append(('pre', t, oh[c], O[t][c], N[t][c]))
for d in range(0, max(N) - kn + 1):  # K and after, on the distance to K
    for c in range(2, len(oh)):
        n_cmp += 1
        if O[ko + d][c] != N[kn + d][c]:
            bad.append(('post', d, oh[c], O[ko + d][c], N[kn + d][c]))
print('cells compared (every column but t and K): %d ; differing cells: %d' % (n_cmp, len(bad)))
for b in bad:
    print('  ', b)
only_birth = all(b[0] == 'pre' and b[1] == 4 and b[2] == 'bst' and b[3] == '1' and b[4] == '2' for b in bad)
print('every differing cell is the bomb status at tick 4, 1 -> 2: %s' % only_birth)
print('new phase 2: Alundra leaves x=%s : first tick with hx != the hx of K: %s' % (N[kn][2], next(t for t in sorted(N) if t > kn and N[t][2] != N[kn][2])))
t1 = next(t for t in sorted(N) if t > kn and N[t][2] != N[kn][2])
print('  = K + %d' % (t1 - kn))
mon = next(t for t in sorted(N) if N[t][8] != '0')
print('new phase 2: money first non-zero at tick %d = K + %d' % (mon, mon - kn))
print('last tick of the new phase 2: %d = K + %d' % (max(N), max(N) - kn))
W = {int(r[0]): r for r in wrow}
diff = [t for t in range(1, max(N) + 1) if any(N[t][c] != W[t][c] for c in range(2, len(oh)))]
print('\nnew phase 2 against the new dep_wb_east_156.tsv, row by row, all columns but t and K: rows compared %d, differing rows %d' % (max(N), len(diff)))
if diff:
    print('first differing tick %d (K + %d), last %d (K + %d)' % (diff[0], diff[0] - kn, diff[-1], diff[-1] - kn))
    for t in diff[:4]:
        print('  t %d: %s' % (t, [(oh[c], N[t][c], W[t][c]) for c in range(2, len(oh)) if N[t][c] != W[t][c]]))
if bad and not only_birth:
    print('\nSTOP: a differing cell outside the bomb status at its birth')
    sys.exit(1)
