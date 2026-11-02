"""cmp_p7.py <key m144_full_hold25.txt> <p7.txt of the probe> : E20.h3d T0 bis (d), P7. Compares the DLL rows (one per tick, the key's columns) with the key tick by tick, column by column:
hero animation asked, x, y, z, ForceZ, ground flag, support (0 / the pot), pot animation asked, z, ForceZ. Prints, per column, the number of ticks that differ and the first tick, then the first rows that differ. Exit code 0 when no column differs."""
import re
import sys

KEY = re.compile(r'^\s*t\s*(\d+) hold=\S+ H ta=(\S+) x=(\S+) y=(\S+) z=(\S+) fz=(-?\d+) gnd=(\d) sup=(\S+) \| P ta=(\d+) z=(\S+) fz=(-?\d+)')
DLL = re.compile(r'^t(\d+) H ta=(\d+) x=(\S+) y=(\S+) z=(\S+) fz=(-?\d+) gnd=(\d) sup=(\S+) \| P ta=(\d+) z=(\S+) fz=(-?\d+)')
COLS = ['hero_ta', 'hero_x', 'hero_y', 'hero_z', 'hero_fz', 'hero_gnd', 'hero_sup', 'pot_ta', 'pot_z', 'pot_fz']


def norm_key(m):
    t = int(m.group(1))
    ta = str(int(m.group(2), 16))
    sup = '0' if int(m.group(8), 16) == 0 else 'NZ'
    return t, [ta, m.group(3), m.group(4), m.group(5), m.group(6), m.group(7), sup, m.group(9), m.group(10), m.group(11)]


def norm_dll(m):
    t = int(m.group(1))
    sup = '0' if m.group(8) == '0' else 'NZ'
    return t, [m.group(2), m.group(3), m.group(4), m.group(5), m.group(6), m.group(7), sup, m.group(9), m.group(10), m.group(11)]


key = {}
for line in open(sys.argv[1], encoding='utf-8', newline='').read().replace('\r', '').split('\n'):
    m = KEY.match(line)
    if m:
        t, v = norm_key(m)
        key[t] = v
dll = {}
for line in open(sys.argv[2], encoding='utf-8', newline='').read().replace('\r', '').split('\n'):
    m = DLL.match(line)
    if m:
        t, v = norm_dll(m)
        dll[t] = v
print('key rows: %d, DLL rows: %d' % (len(key), len(dll)))
diff = {c: [] for c in COLS}
for t in sorted(key):
    for i, c in enumerate(COLS):
        if key[t][i] != dll.get(t, [None] * 10)[i]:
            diff[c].append(t)
bad = False
for c in COLS:
    n = diff[c]
    print('%-9s differs at %3d ticks%s' % (c, len(n), (' (first t%d, last t%d)' % (n[0], n[-1])) if n else ''))
    bad = bad or bool(n)
shown = 0
for t in sorted(set(x for c in COLS for x in diff[c])):
    print('t%03d key %s' % (t, ' '.join(key[t])))
    print('     dll %s' % ' '.join(dll[t]))
    shown += 1
    if shown >= 12:
        break
sys.exit(1 if bad else 0)
