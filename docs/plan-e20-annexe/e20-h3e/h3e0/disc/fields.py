"""Every store and load of the entity fields +0x1D8/+0x1DC/+0x1E0 and +0x1FC/+0x200/+0x204 in ALUN_CD.EXE (France), with the enclosing function start."""
import struct
import sys

from capstone import Cs, CS_ARCH_MIPS, CS_MODE_MIPS32, CS_MODE_LITTLE_ENDIAN

EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
BASE = 0x80020000
OFF = 0x800
data = open(EXE, "rb").read()
text = data[OFF:]
n = len(text) // 4
words = struct.unpack("<%dI" % n, text[: n * 4])

STORE = {0x2B: "sw", 0x29: "sh", 0x28: "sb"}
LOAD = {0x23: "lw", 0x21: "lh", 0x25: "lhu", 0x20: "lb", 0x24: "lbu"}
FIELDS = set(int(a, 16) for a in sys.argv[2].split(",")) if len(sys.argv) > 2 else {0x1D8, 0x1DC, 0x1E0}
mode = sys.argv[1] if len(sys.argv) > 1 else "store"
REG = "zero at v0 v1 a0 a1 a2 a3 t0 t1 t2 t3 t4 t5 t6 t7 s0 s1 s2 s3 s4 s5 s6 s7 t8 t9 k0 k1 gp sp fp ra".split()


def func_start(i):
    j = i
    while j > 0 and i - j < 4000:
        w = words[j]
        if (w >> 16) == 0x27BD and (w & 0x8000):
            return BASE + j * 4
        j -= 1
    return 0


for i, w in enumerate(words):
    op = w >> 26
    imm = w & 0xFFFF
    if imm not in FIELDS:
        continue
    kind = None
    if mode == "store" and op in STORE:
        kind = STORE[op]
    if mode == "load" and op in LOAD:
        kind = LOAD[op]
    if kind is None:
        continue
    rs = (w >> 21) & 31
    rt = (w >> 16) & 31
    print("%08X fn %08X %s %s, 0x%X(%s)" % (BASE + i * 4, func_start(i), kind, REG[rt], imm, REG[rs]))
