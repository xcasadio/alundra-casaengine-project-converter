"""master.py - h3e-r2-m10: one markdown row per departure, parsed from keys/X/dep_<name>.txt (the summary lines written by m10_dep.py).  usage: python -B master.py KEYDIR NAME [NAME ...]"""
import sys
import re
import os

sys.stdout.reconfigure(encoding='utf-8')
kd = sys.argv[1]
names = sys.argv[2:]


def parse(name):
    f = os.path.join(kd, 'dep_%s.txt' % name)
    L = open(f, encoding='utf-8').read().split('\n')

    def g(pat):
        for i, l in enumerate(L, 1):
            if re.search(pat, l):
                return i, l
        return 0, ''
    d = {}
    i, l = g(r'^hero after')
    d['hK'] = re.search(r"hero at K: \('([\d.]+)', '([\d.]+)'", l).groups()
    i, l = g(r'^bomb born')
    d['rest'] = re.search(r'rest at K: \(([\d.]+), ([\d.]+)', l).groups()
    i, l = g(r'^0x95')
    m = re.search(r'returned 1: (?:t\d+ \(K([+-]\d+)\)|none).*0x8F: (?:t\d+ \(K([+-]\d+)\)|none)', l)
    d['vu'] = m.group(1) or '-'
    d['t8f'] = m.group(2) or '-'
    i, l = g(r'^0x5B')
    m = re.search(r'0x5B: (?:t\d+ \(K([+-]\d+)\)|none).*pass \(0x59 ran\): (?:t\d+ \(K([+-]\d+)\)|none)', l)
    d['t5b'] = m.group(1) or '-'
    d['t8d'] = m.group(2) or '-'
    i, l = g(r'^child ground')
    m = re.search(r't\d+ \(K([+-]\d+)\) at \(([\d.]+), ([\d.]+), z ([\d.]+)\)', l)
    d['land'] = ('K%s (%s, %s)' % (m.group(1), m.group(2), m.group(3))) if m else '-'
    i, l = g(r'^money')
    m = re.search(r"money (\d+) -> (\d+) at t\d+ \(K([+-]\d+)\) ; child position the tick before: \('([\d.]+)', '([\d.]+)', '([\d.]+)'", l)
    d['money'] = ('+%d à K%s (enfant en %s, %s, z %s la trame d\'avant)' % (int(m.group(2)) - int(m.group(1)), m.group(3), m.group(4), m.group(5), m.group(6))) if m else '-'
    hurts = [l for l in L if l.startswith('hero HP') and '->' in l]
    if hurts:
        m = re.search(r'HP (\d+) -> (\d+) at t\d+ \(K([+-]\d+)\) ; current anim (\d+)', hurts[0])
        d['hurt'] = 'PV %s→%s à K%s, anim %s' % (m.group(1), m.group(2), m.group(3), m.group(4))
    else:
        d['hurt'] = 'indemne'
    i, l = g(r'^hero at the end')
    d['hend'] = '%s, %s' % re.search(r'\(([\d.]+), ([\d.]+)\)', l).groups()
    return d


print('| départ | Alundra à K → à la fin | repos de la bombe | vu (0x95=1, 0x8E) | blessure | 0x8F=0x8B | 0x5B=0x5E | enfant au sol | 0x8D | argent | fichier |')
print('|---|---|---|---|---|---|---|---|---|---|---|')
for n in names:
    d = parse(n)
    print('| %s | (%s, %s) → (%s) | (%s, %s) | %s | %s | %s | %s | %s | %s | %s | dep_%s.txt |' % (
        n, d['hK'][0], d['hK'][1], d['hend'], d['rest'][0], d['rest'][1], ('K' + d['vu']) if d['vu'] != '-' else 'jamais', d['hurt'], ('K' + d['t8f']) if d['t8f'] != '-' else '-',
        ('K' + d['t5b']) if d['t5b'] != '-' else '-', d['land'], ('K' + d['t8d']) if d['t8d'] != '-' else 'jamais', d['money'], n))
