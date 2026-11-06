"""Disassemble ALUN_CD.EXE (France) between two addresses, marking with X the PCs that the
recomp's PAL capture executed.
Usage: python disasm_range.py <ALUN_CD.EXE> <capture.json> <start hex> <end hex>"""
import json, struct, sys
from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_LITTLE_ENDIAN
exe = open(sys.argv[1], 'rb').read(); BASE, OFF = 0x80020000, 0x800
executed = set()
for e in json.load(open(sys.argv[2])):
    for pc in e.get('executed_pcs', []): executed.add(int(pc, 16))
md = Cs(CS_ARCH_MIPS, CS_MODE_MIPS32 + CS_MODE_LITTLE_ENDIAN)
a0, a1 = int(sys.argv[3], 16), int(sys.argv[4], 16)
for a in range(a0, a1, 4):
    w = struct.unpack_from('<I', exe, OFF + a - BASE)[0]
    ins = list(md.disasm(struct.pack('<I', w), a))
    print('%s %08X %08X  %s' % ('X' if a in executed else ' ', a, w, (ins[0].mnemonic + ' ' + ins[0].op_str) if ins else '.word'))
