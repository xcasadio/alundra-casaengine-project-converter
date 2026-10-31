"""Critic: every instruction-shaped word of the image whose 16-bit immediate is 0x199 (409) or 0x19A, and every word equal to 0x199: where is the pot's type (0x100 + 153) read?"""
import struct, sys
EXE = r"D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted/ALUN_CD.EXE"
data = open(EXE, 'rb').read()
BASE = 0x80020000 - 0x800
OPS = {0x08: 'addi', 0x09: 'addiu', 0x0A: 'slti', 0x0B: 'sltiu', 0x0C: 'andi', 0x0D: 'ori', 0x0E: 'xori', 0x0F: 'lui'}
n = (len(data) // 4) * 4
for i in range(0x800, n, 4):
    w = struct.unpack_from('<I', data, i)[0]
    op = w >> 26
    imm = w & 0xFFFF
    if op in OPS and imm in (0x199, 0x19A):
        print('%08x  %s imm=%#x  (word %08x)' % (BASE + i, OPS[op], imm, w))
    if w == 0x199 or w == 0x19A:
        print('%08x  raw word %#x' % (BASE + i, w))
