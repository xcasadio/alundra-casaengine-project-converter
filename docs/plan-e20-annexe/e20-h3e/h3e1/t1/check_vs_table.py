"""check_vs_table.py - E20.h3e1 T1: every tick-row of t0c/table_b.md (the table that prevails) is compared with the row of the same arc and tick
in the C# data blocks of Alundra.Tests/Arcs/BombRockMap10ArcTests.cs. The only admitted difference: the ground flag of the child at its tick of birth
(the table says `ground 1`, the test writes `x`: not affirmed, O-H3E0-1).
usage: python -B check_vs_table.py TABLE_B.md BombRockMap10ArcTests.cs
"""
import re
import sys

table, cs = sys.argv[1], sys.argv[2]
rows = {}
cur = None
for line in open(cs, encoding='utf-8'):
    m = re.match(r'\s+private static readonly string\[\] (R\d[a-c]?|H1)Rows =', line)
    if m:
        cur = m.group(1)
        rows[cur] = {}
        continue
    m = re.match(r'\s+"(\d+\|[^"]*)",', line)
    if m and cur:
        f = m.group(1).split('|')
        rows[cur][int(f[0])] = f
    if line.strip() == '];':
        cur = None

pat = re.compile(r'hero \(([\d.\-]+), ([\d.\-]+), z ([\d.\-]+)\) PV (\d+) anim \d+ \| bomb \(([\d.\-]+), ([\d.\-]+), z ([\d.\-]+)\) st (\d+) \| Result (\d+) \| pc (\d+) ops (\S+) \| child st (\d+) \(([\d.\-]+|-), ([\d.\-]+|-), z ([\d.\-]+|-)\) ground (\S+) \| money (\d+) \| sway (\d+)')
checked = 0
bad = []
for line in open(table, encoding='utf-8'):
    c = [x.strip() for x in line.split('|')]
    if len(c) < 8 or not re.match(r'\(.*\)', c[1]) or not c[3].isdigit():
        continue
    arc = c[1][1:-1].upper()
    key = {'R2A': 'R2a', 'R2B': 'R2b', 'R2C': 'R2c', 'R3A': 'R3a', 'R3B': 'R3b', 'R4B': 'R4b', 'R4C': 'R4c', 'H1': 'H1', 'R1': 'R1'}.get(arc)
    t = int(c[3])
    m = pat.search(line)
    if not key or not m or key == 'R1':
        continue
    r = rows.get(key, {}).get(t)
    if r is None:
        bad.append((arc, t, 'no row in the test'))
        continue
    hx, hy, hz, hp, bx, by, bz, bst, res, pc, ops, cst, cx, cy, cz, cgr, money, sway = m.groups()
    exp = [str(t), hx, hy, hz, hp, money, bst, bx, by, bz, res, ops, pc, cst]
    if cst != '0':
        exp += [cx, cy, cz, 'x' if cgr == '1' and cx == '252.00' and cz == '64.00' else cgr]
    else:
        exp += ['-', '-', '-', '-']
    exp.append(sway)
    if r != exp:
        bad.append((arc, t, r, exp))
    checked += 1
print('rows of the table compared:', checked, ' differences:', len(bad))
for b in bad:
    print(b)
sys.exit(1 if bad else 0)
