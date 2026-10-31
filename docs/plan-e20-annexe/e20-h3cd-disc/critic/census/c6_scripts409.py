"""Critic: the map event programs (Codes arrays) that carry the little-endian bytes 99 01 (the pot's type 0x199) at an operand position of a known opcode.
Walks each map's Codes with the opcode size table the repo uses (m.SZ), so only real operand positions are looked at. Also lists the opcodes that take a type search."""
import sys, collections
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
import glob, os, re
ids = []
for f in glob.glob(m.MAPS + '/*/*/events/*.events.json'):
    base = os.path.basename(os.path.dirname(os.path.dirname(f.replace(chr(92), '/'))))
    mm = re.search(r'-(\d+)$', base)
    if mm:
        ids.append(int(mm.group(1)))
ids = sorted(set(ids))
hits = collections.Counter()
rows = []
for mid in ids:
    try:
        mp = m.Map(mid)
    except Exception as e:
        continue
    C = mp.C
    pc = 0
    while pc < len(C):
        op = C[pc]
        sz = m.SZ.get(op) or 1
        b = C[pc:pc + sz]
        # operands only (skip the opcode byte)
        for k in range(1, len(b) - 1):
            if b[k] == 0x99 and b[k + 1] == 0x01:
                hits[(op, m.NM.get(op, '?'))] += 1
                rows.append((mid, pc, op, m.NM.get(op, '?'), list(b)))
        pc += sz
print('maps', len(ids))
for k, v in hits.most_common():
    print('opcode %#04x %-40s %d' % (k[0], k[1], v))
for r in rows[:40]:
    print(r)
