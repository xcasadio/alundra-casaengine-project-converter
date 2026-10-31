"""cmp_dll_key.py - INFORMATION ONLY (T0b): the per-tick rows of a probe departure of the DLL against the row of the oracle key of the same departure.
usage: python -B cmp_dll_key.py PROBE_DIR KEYS_A_DIR dll_name:key_name [...]"""
import sys

pd, kd = sys.argv[1], sys.argv[2]
DLL = ['t', 'hx', 'hy', 'hz', 'hp', 'hanim', 'money', 'bst', 'bx', 'by', 'bz', 'ovl', 'ops', 'cst', 'cx', 'cy', 'cz', 'cgr', 'sway', 'blockz']
KEY = ['t', 'K', 'hx', 'hy', 'hz', 'hp', 'hanim', 'htarg', 'money', 'bst', 'bx', 'by', 'bz', 'res', 'bpc', 'ops', 'cst', 'cx', 'cy', 'cz', 'cgr', 'cdir', 'sway']
COMMON = ['hx', 'hy', 'hz', 'hp', 'money', 'bst', 'bx', 'by', 'bz', 'cst', 'cx', 'cy', 'cz', 'cgr', 'sway']


def num(v):
    if v == '-':
        return 0.0
    try:
        return float(v)
    except ValueError:
        return v


for spec in sys.argv[3:]:
    dn, kn = spec.split(':')
    d = {}
    started = False
    for l in open('%s/dep_%s.txt' % (pd, dn), encoding='utf-8'):
        l = l.rstrip('\n')
        if l.startswith('t\thx'):
            started = True
            continue
        if started and l:
            f = l.split('\t')
            d[int(f[0])] = dict(zip(DLL, f))
    k = {}
    for l in open('%s/dep_%s.tsv' % (kd, kn), encoding='utf-8').read().split('\n')[2:]:
        if l.strip():
            f = l.split('\t')
            k[int(f[0])] = dict(zip(KEY, f))
    n = min(max(d), max(k))
    print('=== %s vs key %s: ticks compared 1..%d (probe %d, key %d)' % (dn, kn, n, max(d), max(k)))
    for c in COMMON:
        bad = [t for t in range(1, n + 1) if abs(num(d[t][c]) - num(k[t][c])) > 0.006]
        if bad:
            first = bad[0]
            print('  %-6s differs on %d ticks, first at t%d: probe %s key %s ; ticks %s' % (c, len(bad), first, d[first][c], k[first][c], bad[:12]))
    ok = [c for c in COMMON if all(abs(num(d[t][c]) - num(k[t][c])) <= 0.006 for t in range(1, n + 1))]
    print('  identical columns over the range:', ' '.join(ok))
