"""Critic's own PS-X EXE reader + small R3000 disassembler (independent of the discoverer's tools)."""
import struct, sys
P = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
D = open(P, 'rb').read()
assert D[:8] == b'PS-X EXE'
PC, GP, TA, TS = struct.unpack_from('<IIII', D, 0x10)

def off(a):
    assert TA <= a < TA + TS, hex(a)
    return a - TA + 0x800
def u32(a): return struct.unpack_from('<I', D, off(a))[0]
def s32(a): return struct.unpack_from('<i', D, off(a))[0]
def u16(a): return struct.unpack_from('<H', D, off(a))[0]
def s16(a): return struct.unpack_from('<h', D, off(a))[0]
def u8(a): return D[off(a)]

R = ['zero','at','v0','v1','a0','a1','a2','a3','t0','t1','t2','t3','t4','t5','t6','t7',
     's0','s1','s2','s3','s4','s5','s6','s7','t8','t9','k0','k1','gp','sp','fp','ra']

def sx(v, b=16):
    return v - (1 << b) if v & (1 << (b - 1)) else v

def dis(a):
    w = u32(a)
    op = w >> 26; rs = (w >> 21) & 31; rt = (w >> 16) & 31; rd = (w >> 11) & 31
    sh = (w >> 6) & 31; fn = w & 63; im = w & 0xFFFF; si = sx(im)
    r = lambda i: '$' + R[i]
    if w == 0: return 'nop'
    if op == 0:
        m = {0x00:'sll',0x02:'srl',0x03:'sra'}
        if fn in m: return f'{m[fn]} {r(rd)}, {r(rt)}, {sh}'
        if fn == 0x08: return f'jr {r(rs)}'
        if fn == 0x09: return f'jalr {r(rd)}, {r(rs)}'
        if fn in (0x18,0x19,0x1a,0x1b): return f'{["mult","multu","div","divu"][fn-0x18]} {r(rs)}, {r(rt)}'
        if fn == 0x10: return f'mfhi {r(rd)}'
        if fn == 0x12: return f'mflo {r(rd)}'
        m3 = {0x04:'sllv',0x06:'srlv',0x07:'srav'}
        if fn in m3: return f'{m3[fn]} {r(rd)}, {r(rt)}, {r(rs)}'
        m2 = {0x20:'add',0x21:'addu',0x22:'sub',0x23:'subu',0x24:'and',0x25:'or',0x26:'xor',0x27:'nor',0x2a:'slt',0x2b:'sltu'}
        if fn in m2: return f'{m2[fn]} {r(rd)}, {r(rs)}, {r(rt)}'
        return f'.word {w:08x}'
    if op == 1:
        n = {0:'bltz',1:'bgez',16:'bltzal',17:'bgezal'}.get(rt, '?')
        return f'{n} {r(rs)}, 0x{a+4+si*4:08x}'
    if op in (2, 3):
        return f'{"j" if op==2 else "jal"} 0x{((a+4)&0xF0000000)|((w&0x3FFFFFF)<<2):08x}'
    if op in (4, 5): return f'{"beq" if op==4 else "bne"} {r(rs)}, {r(rt)}, 0x{a+4+si*4:08x}'
    if op in (6, 7): return f'{"blez" if op==6 else "bgtz"} {r(rs)}, 0x{a+4+si*4:08x}'
    mi = {8:'addi',9:'addiu',10:'slti',11:'sltiu',12:'andi',13:'ori',14:'xori'}
    if op in mi: return f'{mi[op]} {r(rt)}, {r(rs)}, {si if op in (8,9,10,11) else "0x%x"%im}'
    if op == 15: return f'lui {r(rt)}, 0x{im:x}'
    ml = {32:'lb',33:'lh',35:'lw',36:'lbu',37:'lhu',40:'sb',41:'sh',43:'sw'}
    if op in ml: return f'{ml[op]} {r(rt)}, {si}({r(rs)})'
    return f'.word {w:08x}'

def listing(a0, a1):
    for a in range(a0, a1, 4):
        print(f'{a:08x}  {u32(a):08x}  {dis(a)}')

if __name__ == '__main__':
    listing(int(sys.argv[1], 16), int(sys.argv[2], 16))
