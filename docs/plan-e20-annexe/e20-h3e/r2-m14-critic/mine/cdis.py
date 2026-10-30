"""cdis.py - critic's own disassembler of ALUN_CD.EXE (France), independent of the report's bench. usage: python -B cdis.py START_HEX [COUNT]"""
import sys, struct
from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_LITTLE_ENDIAN
P = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
D = open(P, 'rb').read()
T = struct.unpack_from('<I', D, 0x18)[0]
def u32(a): return struct.unpack_from('<I', D, 0x800 + a - T)[0]
def u8(a): return D[0x800 + a - T]
md = Cs(CS_ARCH_MIPS, CS_MODE_MIPS32 + CS_MODE_LITTLE_ENDIAN)
if __name__ == '__main__':
    a = int(sys.argv[1], 16); n = int(sys.argv[2]) if len(sys.argv) > 2 else 40
    for i in range(n):
        w = u32(a + 4 * i)
        r = list(md.disasm(w.to_bytes(4, 'little'), a + 4 * i))
        print('0x%08x  %08x  %s' % (a + 4 * i, w, ('%-8s %s' % (r[0].mnemonic, r[0].op_str)) if r else '.word'))
