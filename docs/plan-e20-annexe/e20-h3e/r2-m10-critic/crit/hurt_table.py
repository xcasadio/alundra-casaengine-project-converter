import glob, os, sys, re
A = sys.argv[1]
def load(fn):
    return [l.rstrip('\n').split('\t') for l in open(fn) if not l.startswith('#') and not l.startswith('t\t')]
def key(f):
    m = re.search(r'_(east|north|reb)_(\d+)\.tsv', f); return (m.group(1), int(m.group(2)))
for fn in sorted(glob.glob(A + '/dep_*.tsv'), key=key):
    rows = load(fn)
    Kt = next(int(r[0]) for r in rows if r[1] == '0')
    hurt = next((r for i, r in enumerate(rows) if i and r[5] != rows[i-1][5]), None)
    gain = next((r for i, r in enumerate(rows) if i and r[8] != rows[i-1][8]), None)
    land = next((r for r in rows if r[16] != '0' and r[20] == '1' and int(r[0]) > Kt + 52), None)
    print('%-18s hurt=%s hero end=(%s,%s) | gain=%s child@gain=(%s,%s,z%s) | landing row=%s' % (os.path.basename(fn)[4:-4], ('K+%d' % (int(hurt[0]) - Kt)) if hurt else '-', rows[-1][2], rows[-1][3], ('K+%d' % (int(gain[0]) - Kt)) if gain else 'NONE', gain[17] if gain else '', gain[18] if gain else '', gain[19] if gain else '', ('K+%d (%s,%s)' % (int(land[0]) - Kt, land[17], land[18])) if land else '-'))
