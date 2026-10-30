import sys, re, glob, os
d = sys.argv[1]
def parse(f):
    L = open(f).read().split('\n')
    g = lambda pat: next((l for l in L if re.search(pat, l)), '')
    hd = g(r'^DEPARTURE'); m = re.search(r'hero \((\d+), (\d+)\) facing (\w+)', hd)
    press = g(r'^hero after'); rest = g(r'^bomb born'); prog = g(r'^0x95'); hurt = [l for l in L if l.startswith('hero HP')]
    f1 = lambda pat, s: (re.search(pat, s).group(1) if re.search(pat, s) else '-')
    return dict(x=int(m.group(1)), y=int(m.group(2)), t4=f1(r'\((\d+\.\d+), ', press), rest=f1(r'rest at K: \(([\d.]+, [\d.]+)', rest), vu=f1(r'0x95 program run returned 1: t\d+ \(K([+-]\d+)\)', prog),
                hurt=(f1(r'at t\d+ \(K([+-]\d+)\)', hurt[0]) if hurt else '-'), hp=(f1(r'-> (\d+) at', hurt[0]) if hurt else '10'), anim=(f1(r'current anim (\d+)', hurt[0]) if hurt else '-'), f=f)
for kind, key in (('east', 'x'), ('north', 'y')):
    fs = sorted(glob.glob(os.path.join(d, 'scan_%s_*.txt' % kind)), key=lambda f: int(re.search(r'_(\d+)\.txt', f).group(1)))
    print('--- %s : departure, hero after the press, rest of the bomb, vu tick (K+), hurt tick (K+), HP after' % kind)
    for f in fs:
        r = parse(f)
        print('%s=%d  press->%s  rest=(%s)  vu=K%s  hurt=K%s  HP=%s  [%s]' % (key, r[key], r['t4'], r['rest'], r['vu'], r['hurt'], r['hp'], os.path.basename(f)))
