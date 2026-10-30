"""scan_mapbyte.py - who reads the map-header byte +0xA ([[0x800E4334] + 0xA]) and who calls the effect creators 0x8003BDD8 / 0x8003BE74 (static scan of ALUN_CD.EXE (France), text 0x80010000-0x800A0000)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from bx import *

LO, HI = 0x80020000, 0x800A0000
code = data[off(LO): off(HI)]
md.skipdata = True
ins = list(md.disasm(code, LO))
print('instructions', len(ins))
by_addr = {i.address: k for k, i in enumerate(ins)}
# 1. lw rX, 0x4334(rY) (rY loaded with lui 0x800e within 6 previous instructions)
hits = []
for k, i in enumerate(ins):
    if i.mnemonic == 'lw' and i.op_str.endswith('0x4334($v0)') or (i.mnemonic == 'lw' and '0x4334(' in i.op_str):
        hits.append(k)
print('loads of [0x800E4334+...]: %d' % len(hits))
for k in hits:
    window = ins[k:k + 14]
    reads = [w for w in window if w.mnemonic in ('lbu', 'lb', 'lhu', 'lh', 'lw') and '(' in w.op_str]
    # list the first few byte/half loads with small immediates after the pointer load
    tgt = ins[k].op_str.split(',')[0].strip()
    offs = []
    for w in window[1:]:
        if w.mnemonic in ('lbu', 'lb', 'lh', 'lhu', 'lw', 'sb', 'sh', 'sw') and '(%s)' % tgt in w.op_str:
            offs.append((w.address, w.mnemonic, w.op_str))
    print('  %08x  %s | %s' % (ins[k].address, ins[k].op_str, '; '.join('%08x %s %s' % o for o in offs[:4])))

# 2. direct callers of the effect creators
for name, tgt in (('CreateEffect 0x8003BDD8', 0x8003BDD8), ('CreateAttached 0x8003BE74', 0x8003BE74), ('CreateDetached 0x8003BFE8', 0x8003BFE8)):
    cs = [i.address for i in ins if i.mnemonic == 'jal' and int(i.op_str, 16) == tgt]
    print('%s: %d callers' % (name, len(cs)))
    print('  ' + ' '.join('%08x' % c for c in cs))
