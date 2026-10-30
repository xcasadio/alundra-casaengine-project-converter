"""c_blockz.py - critic: sensitivity of the rock key to the birth height of the child (the harness writes the block z = 9<<20 + 1 raw; the binary's 0x8B copies the host's current PosZ, 0x8004033C-0x80040414).
usage: python -B c_blockz.py OUT"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'bench'))
import r2_rock as RK
out = []
for x in (300, 316, 324):
    for zpx in (144, 145, 152, 160):
        RK.BLOCK = (228, 408, zpx << 16)
        lines = []
        ev = RK.run(x, out=lines.append)
        RK.report(ev, x, out=lines.append)
        one = [l for l in lines if l.startswith('ONELINE')][0]
        out.append('blockz=%d ' % zpx + one)
open(sys.argv[1], 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
