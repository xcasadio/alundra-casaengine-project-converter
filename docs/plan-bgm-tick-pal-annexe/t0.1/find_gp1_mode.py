"""Locate the GP1(08h) display-mode construction (libgpu PutDispEnv) in ALUN_CD.EXE (France)
and report which of its branches the recomp's PAL capture executed.
Usage: python -I t01_dispenv.py <ALUN_CD.EXE> <capture.json>"""
import json, struct, sys
from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_LITTLE_ENDIAN

exe = open(sys.argv[1], 'rb').read()
BASE, OFF = 0x80020000, 0x800
text = exe[OFF:]
words = struct.unpack('<%dI' % (len(text) // 4), text[: len(text) // 4 * 4])

executed = set()
for e in json.load(open(sys.argv[2])):
    for pc in e.get('executed_pcs', []):
        executed.add(int(pc, 16))

md = Cs(CS_ARCH_MIPS, CS_MODE_MIPS32 + CS_MODE_LITTLE_ENDIAN)

hits = []
for i, w in enumerate(words):
    if (w >> 26) == 0x0F and (w & 0xFFFF) == 0x0800:  # lui $rt, 0x0800
        hits.append(BASE + 4 * i)
print('lui 0x0800 sites:', ' '.join('%08X' % h for h in hits))

def dis(start, count):
    i0 = (start - BASE) // 4
    for k in range(count):
        a = start + 4 * k
        w = words[i0 + k]
        ins = list(md.disasm(struct.pack('<I', w), a))
        txt = ('%s %s' % (ins[0].mnemonic, ins[0].op_str)) if ins else '.word'
        mark = 'X' if a in executed else ' '
        print('%s %08X %08X  %s' % (mark, a, w, txt))

for h in hits:
    # find function start: previous addiu $sp,$sp,-N
    i = (h - BASE) // 4
    j = i
    while j > 0 and not ((words[j] >> 16) == 0x27BD and (words[j] & 0x8000)):
        j -= 1
    print('\n=== site %08X, function start %08X ===' % (h, BASE + 4 * j))
    dis(BASE + 4 * j, min(200, (i - j) + 120))
