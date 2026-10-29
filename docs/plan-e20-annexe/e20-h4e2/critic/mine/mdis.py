import sys, struct
from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_LITTLE_ENDIAN
EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
D = open(EXE, 'rb').read()
PC0, GP0, TA, TS = struct.unpack_from("<IIII", D, 0x10)
def off(a): return 0x800 + (a - TA)
md = Cs(CS_ARCH_MIPS, CS_MODE_MIPS32 + CS_MODE_LITTLE_ENDIAN)
md.detail = False
def dis(a, n):
    code = D[off(a):off(a) + 4 * n]
    for i in md.disasm(code, a):
        print("%08X: %08X  %-8s %s" % (i.address, struct.unpack_from('<I', D, off(i.address))[0], i.mnemonic, i.op_str))
if __name__ == '__main__':
    a = int(sys.argv[1], 16); n = int(sys.argv[2]); dis(a, n)
