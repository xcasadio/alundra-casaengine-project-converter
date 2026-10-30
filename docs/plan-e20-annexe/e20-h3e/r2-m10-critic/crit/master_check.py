import glob, os, sys
A = sys.argv[1]
def load(fn):
    return [l.rstrip('\n').split('\t') for l in open(fn) if not l.startswith('#') and not l.startswith('t\t')]
names = ['east_150','east_153','east_156','east_161','east_163','east_164','east_165','east_168','east_176','east_180','reb_190','reb_194','reb_198','reb_202','north_468','north_492','north_498']
for n in names:
    rows = load(os.path.join(A, 'dep_%s.tsv' % n))
    Kt = next(int(r[0]) for r in rows if r[1] == '0')
    def rel(t): return t - Kt
    vu = next((r for r in rows if '95' in r[15].split(',') and r[13] == '1'), None)
    r8f = next((r for r in rows if '8F' in r[15].split(',')), None)
    r5b = next((r for r in rows if '5B' in r[15].split(',')), None)
    r8d = next((r for r in rows if '59' in r[15].split(',')), None)
    hurt = next((r for i, r in enumerate(rows) if i and r[5] != rows[i-1][5]), None)
    gain = next((r for i, r in enumerate(rows) if i and r[8] != rows[i-1][8]), None)
    grd = next((r for r in rows if r[16] != '0' and r[20] == '1'), None)
    last = rows[-1]
    print('%-10s K=t%d  vu=%s  hurt=%s(%s->%s anim %s)  8F/8B=%s  5B/5E=%s  ground=%s(%s,%s,z%s)  8D/59=%s  gain=%s child@gain=(%s,%s,z%s) | hero end=(%s,%s) rest bomb@K=(%s,%s)' % (
        n, Kt, 'K+%d' % rel(int(vu[0])) if vu else '-', 'K+%d' % rel(int(hurt[0])) if hurt else '-', rows[int(hurt[0])-2][5] if hurt else '', hurt[5] if hurt else '', hurt[6] if hurt else '',
        'K+%d' % rel(int(r8f[0])) if r8f else '-', 'K+%d' % rel(int(r5b[0])) if r5b else '-', 'K+%d' % rel(int(grd[0])) if grd else '-', grd[17] if grd else '', grd[18] if grd else '', grd[19] if grd else '',
        'K+%d' % rel(int(r8d[0])) if r8d else '-', 'K+%d' % rel(int(gain[0])) if gain else '-', gain[17] if gain else '', gain[18] if gain else '', gain[19] if gain else '', last[2], last[3],
        [r for r in rows if r[0] == str(Kt)][0][10], [r for r in rows if r[0] == str(Kt)][0][11]))
