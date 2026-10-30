"""Every access (lw/sw/lh/lhu/lb/lbu/sh/sb) with offset 0x7164 / 0x7160 / 0x715C (the three words of the item in use) in the whole text segment, with the preceding lui.  Read-only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scan
TEXT0, N, W = scan.TEXT0, scan.N, scan.W
names = {0x7164: '[0x80127164] item in use', 0x7160: '[0x80127160] phase', 0x715C: '[0x8012715C] counter'}
for i in range(N):
    w = W[i]
    op, rs, rt, imm = w >> 26, (w >> 21) & 31, (w >> 16) & 31, w & 0xFFFF
    if op in (0x20, 0x21, 0x23, 0x24, 0x25, 0x28, 0x29, 0x2B) and imm in names:
        # find the lui feeding rs within 6 instructions
        lui = None
        for j in range(1, 8):
            ww = W[i - j]
            if (ww >> 26) == 0x0F and ((ww >> 16) & 31) == rs:
                lui = ww & 0xFFFF
                break
        kind = {0x23: 'lw', 0x2B: 'sw', 0x25: 'lhu', 0x21: 'lh', 0x24: 'lbu', 0x20: 'lb', 0x29: 'sh', 0x28: 'sb'}[op]
        a = TEXT0 + 4 * i
        print("%08x fn=%08x %-3s %s  (lui %s)" % (a, scan.func_of(a) or 0, kind, names[imm], hex(lui) if lui is not None else None))
