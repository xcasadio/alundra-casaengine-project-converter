"""pick_offline.py - INFORMATION ONLY: the rule C2 (boxes at the END of the previous tick, both) on the per-tick rows of a probe (DLL) or of a key (.tsv).
usage: python -B pick_offline.py dll PROBE_FILE | key KEY_TSV"""
import sys

kind, path = sys.argv[1], sys.argv[2]
rows = {}
if kind == 'dll':
    started = False
    for l in open(path, encoding='utf-8'):
        l = l.rstrip('\n')
        if l.startswith('t\thx'):
            started = True
            continue
        if started and l:
            f = l.split('\t')
            rows[int(f[0])] = dict(hx=float(f[1]), hy=float(f[2]), hz=float(f[3]), money=int(f[6]), cst=int(f[13]), cx=float(f[14]), cy=float(f[15]), cz=float(f[16]))
else:
    for l in open(path, encoding='utf-8').read().split('\n')[2:]:
        if l.strip():
            f = l.split('\t')
            v = lambda s: 0.0 if s == '-' else float(s)
            rows[int(f[0])] = dict(hx=v(f[2]), hy=v(f[3]), hz=v(f[4]), money=int(f[8]), cst=int(f[16]), cx=v(f[17]), cy=v(f[18]), cz=v(f[19]))


def ov(r):
    return -16 < r['cx'] - r['hx'] < 17 and -11 < r['cy'] - r['hy'] < 12 and -8 < r['cz'] - r['hz'] < 32


actual = next((t for t in sorted(rows) if t > 1 and rows[t]['money'] != rows[t - 1]['money']), None)
pred_prev = next((t for t in sorted(rows) if t > 1 and rows[t - 1]['cst'] == 2 and ov(rows[t - 1])), None)
pred_cur = next((t for t in sorted(rows) if t > 1 and rows[t - 1]['cst'] == 2 and ov(dict(rows[t - 1], hx=rows[t]['hx'], hy=rows[t]['hy'], hz=rows[t]['hz']))), None)
pred_cur_both = next((t for t in sorted(rows) if t > 1 and rows[t]['cst'] == 2 and ov(rows[t])), None)
print('%s: actual money tick %s ; C2 both-prev %s ; child-prev hero-current %s ; both current %s' % (path.split('/')[-1], actual, pred_prev, pred_cur, pred_cur_both))
