import sys, re, glob, os
d = sys.argv[1]
order = sys.argv[2:] or None
files = sorted(glob.glob(os.path.join(d, 'dep_*.txt')))
for f in files:
    name = os.path.basename(f)[4:-4]
    L = open(f).read().split('\n')
    g = lambda pat: next((l for l in L if re.search(pat, l)), '')
    hd = g(r'^DEPARTURE')
    hero = re.search(r'hero \((\d+), (\d+)\) facing (\w+)', hd)
    press = g(r'^hero after')
    rest = g(r'^bomb born')
    prog = g(r'^0x95')
    p2 = g(r'^0x5B')
    land = g(r'^child ground')
    money = g(r'^money')
    hurt = [l for l in L if l.startswith('hero HP')]
    K = g(r'^K = ')
    def f1(pat, s):
        m = re.search(pat, s); return m.group(1) if m else '?'
    print('%-10s K=%s hero_t4=%s rest=%s' % (name, f1(r'tick (\d+)', K), f1(r'\((\d+\.\d+), ', press), f1(r'rest at K: \(([\d.]+, [\d.]+)', rest)))
    print('           0x95/0x8E %s ; 0x8F/0x8B %s ; 0x5B/0x5E %s ; 0x8D %s' % (f1(r'0x95 program run returned 1: t\d+ \((K[+-]\d+)\)', prog), f1(r'0x8F: t\d+ \((K[+-]\d+)\)', prog), f1(r'0x5B: t\d+ \((K[+-]\d+)\)', p2), f1(r'0x8D pass \(0x59 ran\): (.*)$', p2)))
    print('           %s' % land)
    print('           %s' % money)
    for h in hurt: print('           %s' % h)
