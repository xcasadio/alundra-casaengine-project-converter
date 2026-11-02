"""filter_full.py <full key> <seeded key> : E20.h3d T0 bis (a0). Reduces the lines of the full key (one per tick) from the t100 to the lines where the state (hero, pot, sounds; the `hold` column excluded) changes against the previous tick
(the rule of the original h3d_m144.py, `prev` carried from the t1), and compares the result with the seeded key (header comprised), character by character. Prints the counts and EQUAL or the first difference. Exit code 0 when equal."""
import re
import sys


def load(path):
    with open(path, encoding='utf-8', newline='') as f:
        return [x for x in f.read().replace('\r', '').split('\n') if x.strip()]


full = load(sys.argv[1])
seed = load(sys.argv[2])
header, rows = full[0], full[1:]
out = [header]
prev = None
for line in rows:
    m = re.match(r'\s*t\s*(\d+) hold=\S+ (.*)$', line)
    t, state = int(m.group(1)), m.group(2)
    if state != prev and t >= 100:
        out.append(re.sub(r'^\s*t\s*(\d+)', lambda mm: ' t%3d' % int(mm.group(1)), line))
    prev = state
print('full key: %d tick lines (t%s to t%s); filtered: %d lines; seeded key: %d lines' % (
    len(rows), re.match(r'\s*t\s*(\d+)', rows[0]).group(1), re.match(r'\s*t\s*(\d+)', rows[-1]).group(1), len(out), len(seed)))
if out == seed:
    print('EQUAL')
    sys.exit(0)
for a, b in zip(out, seed):
    if a != b:
        print('FIRST DIFFERENCE\nfiltered:', a, '\nseeded  :', b)
        break
sys.exit(1)
