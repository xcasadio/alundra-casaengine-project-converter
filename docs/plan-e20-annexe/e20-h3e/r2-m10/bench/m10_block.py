"""m10_block.py - h3e-r2-m10: the first ticks of the rock block (record 104 spawned by the REAL 0x8003A1B8) and of its program C[75] run by the REAL runner: program counter offset, opcodes run, z of the block, flags word, per tick.
usage: python -B m10_block.py [ticks]"""
import sys
from m10run import *
NT = int(sys.argv[1]) if len(sys.argv) > 1 else 30
R = Run(156, 440, 'right', flags=(215, 712), events=True)
m = R.m
blk = R.blk
print('block slot %d : record %d, type %d, program index bytes A..F = %s, born at (%.2f, %.2f, z %.2f), status %d, flags %#x' % (
    (blk - HERO) // 0x294, m.peeks(blk + 0x48), m.peeks(blk + 0x68), [m.peeks(blk + 0x4C + 4 * k) for k in range(6)], pos(m, blk)[0], pos(m, blk)[1], pos(m, blk)[2], m.peeks(blk + 0x10), m.peek(blk + 0x6C)))
print('map-page tables: C table[75] offset in the map code = %d ; code base %#x' % (R.md.tables[2][75], CODE_ADDR))
for t in range(1, NT + 1):
    row = R.step(0)
    print('t%02d  status %d  z %.2f  pc offset %5d  flags %#x  Result %d  opcodes run by the program: %s' % (t, m.peeks(blk + 0x10), row['bkz'], row['bpc'], m.peek(blk + 0x6C), row['res'], ','.join('%02X' % o for o in row['ops']) or '-'))
print('uninitialised reads: %d' % len(m.uninit_reads))
