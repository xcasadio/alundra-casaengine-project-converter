"""Whole-binary scan: every read of the hero animation (+0x88 of any base, or absolute 0x80127DB8) and every read of the item-in-use word
[0x80127164] with an immediate 0x20..0x24 nearby. Candidates only; each is then read by hand. Read-only."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import scan, bx

TEXT0, N, W = scan.TEXT0, scan.N, scan.W


def dec(w):
    op = w >> 26
    rs = (w >> 21) & 31
    rt = (w >> 16) & 31
    imm = w & 0xFFFF
    simm = imm - 0x10000 if imm & 0x8000 else imm
    return op, rs, rt, imm, simm


def imm_hits(w):
    """immediate operand in 0x1F..0x25 for the typical compare forms"""
    op, rs, rt, imm, simm = dec(w)
    if op in (9, 10, 11, 12, 13, 14, 8):  # addiu slti sltiu andi ori xori addi
        for v in range(0x1F, 0x26):
            if imm == v or simm == -v:
                return True
    return False


# reads of +0x88 : lw rt, 0x88(rs)
sites = []
for i in range(N):
    w = W[i]
    op, rs, rt, imm, simm = dec(w)
    a = TEXT0 + 4 * i
    kind = None
    if op == 0x23 and imm == 0x88:
        kind = 'lw +0x88'
    elif op == 0x23 and imm == 0x7DB8:
        kind = 'lw abs 0x80127DB8'
    elif op == 0x23 and imm == 0x7164:
        kind = 'lw abs 0x80127164 (item in use)'
    elif op == 0x2B and imm == 0x7164:
        kind = 'sw abs 0x80127164'
    elif op == 0x2B and imm == 0x7DB8:
        kind = 'sw abs 0x80127DB8 (hero anim write)'
    if not kind:
        continue
    # look ahead up to 8 words, not crossing a function start
    hit = []
    for j in range(1, 9):
        if i + j >= N:
            break
        w2 = W[i + j]
        if imm_hits(w2):
            hit.append((TEXT0 + 4 * (i + j), w2))
    sites.append((a, kind, hit))

print("total candidate loads/stores:", len(sites))
for a, kind, hit in sites:
    if kind.startswith('sw') or hit:
        f = scan.func_of(a)
        print("%08x %-40s fn=%08x  nearby-imm=%s" % (a, kind, f or 0, ["%08x" % h[0] for h in hit]))
