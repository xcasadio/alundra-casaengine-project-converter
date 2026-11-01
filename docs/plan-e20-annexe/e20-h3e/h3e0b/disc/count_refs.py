"""Every load and store of the word 0x80134360 in ALUN_CD.EXE (France), by the offset 0x4360 after a lui 0x8013 in the same window. usage: count_refs.py"""
import struct

EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
BASE = 0x80020000
OFF = 0x800
data = open(EXE, "rb").read()
n = (len(data) - OFF) // 4
words = struct.unpack("<%dI" % n, data[OFF:OFF + 4 * n])
NAMES = {0x23: "lw", 0x2B: "sw", 0x21: "lh", 0x25: "lhu", 0x29: "sh"}
for i, w in enumerate(words):
    op = w >> 26
    if op not in NAMES or (w & 0xFFFF) != 0x4360:
        continue
    rs = (w >> 21) & 31
    found = False
    for k in range(1, 12):
        if i - k < 0:
            break
        p = words[i - k]
        if (p >> 26) == 0x0F and ((p >> 16) & 31) == rs and (p & 0xFFFF) == 0x8013:
            found = True
            break
    if found:
        print("%08X %s r%d, 0x4360(r%d)" % (BASE + 4 * i, NAMES[op], (w >> 16) & 31, rs))
