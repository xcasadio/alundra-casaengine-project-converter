"""Direct accesses to the inventory counter of item 32 (0x82) / 40 (0xA2) : lh/lhu/sh with that offset, in the text segment.  The inventory is [0x8017631C] + 4*item + 2.  Also loads of 0x8017631C near them."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scan
TEXT0, N, W = scan.TEXT0, scan.N, scan.W
for i in range(N):
    w = W[i]
    op, rs, rt, imm = w >> 26, (w >> 21) & 31, (w >> 16) & 31, w & 0xFFFF
    if op in (0x21, 0x25, 0x29) and imm in (0x82, 0xA2):
        a = TEXT0 + 4 * i
        print("%08x fn=%08x op=%#x offset=%#x (item %d) base=r%d" % (a, scan.func_of(a) or 0, op, imm, 32 if imm == 0x82 else 40, rs))
print("done")
