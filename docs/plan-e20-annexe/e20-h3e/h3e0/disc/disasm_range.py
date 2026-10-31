"""Disassemble a range of ALUN_CD.EXE (France). usage: dis.py <start hex> <end hex>"""
import sys

from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_LITTLE_ENDIAN

EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
BASE = 0x80020000
OFF = 0x800
data = open(EXE, "rb").read()
start = int(sys.argv[1], 16)
end = int(sys.argv[2], 16)
md = Cs(CS_ARCH_MIPS, CS_MODE_MIPS32 | CS_MODE_LITTLE_ENDIAN)
code = data[OFF + start - BASE: OFF + end - BASE]
for i in md.disasm(code, start):
    print("%08X %s %s" % (i.address, i.mnemonic, i.op_str))
