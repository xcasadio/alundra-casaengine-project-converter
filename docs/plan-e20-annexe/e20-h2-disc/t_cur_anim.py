"""Reads of +0x90 (CurrentAnimationId) and +0x88 (TargetAnimationId) in the hero-specific functions (0x8002E000..0x80037000), with the instruction forms that follow.  Read-only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scan, bx
TEXT0, N, W = scan.TEXT0, scan.N, scan.W
def dec(w):
    return w >> 26, (w >> 21) & 31, (w >> 16) & 31, w & 0xFFFF
for off in (0x88, 0x90):
    print("== lw +%#x" % off)
    for i in range(N):
        a = TEXT0 + 4 * i
        if not (0x8002E000 <= a < 0x80037800):
            continue
        op, rs, rt, imm = dec(W[i])
        if op == 0x23 and imm == off:
            nxt = []
            for j in range(1, 6):
                if i + j < N:
                    o2, rs2, rt2, im2 = dec(W[i + j])
                    nxt.append("%08x:%s" % (a + 4 * j, bx.md.disasm(W[i + j].to_bytes(4, 'little'), a + 4 * j).__next__().mnemonic + ' ' + bx.md.disasm(W[i + j].to_bytes(4, 'little'), a + 4 * j).__next__().op_str if True else ''))
            print("%08x fn=%08x : %s" % (a, scan.func_of(a) or 0, ' | '.join(nxt[:4])))
