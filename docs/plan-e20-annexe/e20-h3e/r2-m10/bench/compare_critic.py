"""compare_critic.py: the integrated scan (keys/scanA) against the SEPARATE keys of the critic (c_k3_hero_scan.txt, c_k3_north_scan.txt, harness: real MovePlayer + real C62 + the real 0x95 called by the harness after each tick)."""
import re, os, sys
base = sys.argv[1]
crit = sys.argv[2]
def mine(kind, v):
    L = open(base + 'scan_%s_%d.txt' % (kind, v)).read().split('\n')
    g = lambda pat: next((l for l in L if re.search(pat, l)), '')
    rest = re.search(r'rest at K: \(([\d.]+), ([\d.]+)', g(r'^bomb born')).groups()
    vu = re.search(r'returned 1: (?:t\d+ \(K([+-]\d+)\)|none)', g(r'^0x95')).group(1) or '-'
    hurts = [l for l in L if l.startswith('hero HP') and '->' in l]
    h = re.search(r'\(K([+-]\d+)\)', hurts[0]).group(1) if hurts else None
    return rest, vu, h
def theirs(path):
    out = {}
    txt = open(path, newline='').read().replace('\r', ' ')
    for m in re.finditer(r'hero \((\d+), (\d+)\) (\w+): bomb at \(([\d.]+), ([\d.]+)\)\s+t(\w+) \(= K\+(\w+), seen by the program at K\+(\w+)\)\s+hero hp (\d+) -> (\d+), first change at t(\w+) \(= K\+(\w+)\)', txt):
        out[(int(m.group(1)), int(m.group(2)))] = (m.group(4), m.group(5), m.group(8), m.group(12))
    return out
tot = bad = 0
for path, kind in ((crit + 'c_k3_hero_scan.txt', 'east'), (crit + 'c_k3_north_scan.txt', 'north')):
    for (x, y), (bx, by, seen, hurt) in sorted(theirs(path).items()):
        v = x if kind == 'east' else y
        if not os.path.exists(base + 'scan_%s_%d.txt' % (kind, v)):
            continue
        rest, vu, h = mine(kind, v)
        ok = (rest == (bx, by)) and ((vu == '+' + seen) if seen != 'None' else (vu == '-')) and ((h == '+' + hurt) if hurt != 'None' else (h is None))
        tot += 1
        if not ok:
            bad += 1
            print('MISMATCH', kind, v, 'critic', (bx, by, seen, hurt), 'integrated', rest, vu, h)
        else:
            print('same   ', kind, v, 'rest', rest, 'vu K%s' % vu, 'hurt', h)
print('compared %d departures: %d mismatches' % (tot, bad))
