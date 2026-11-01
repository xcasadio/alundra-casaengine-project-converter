"""The jal callers of addresses in ALUN_CD.EXE (France). usage: callers.py <hex> [<hex> ...]"""
import struct
import sys

EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
BASE = 0x80020000
OFF = 0x800
data = open(EXE, "rb").read()
n = (len(data) - OFF) // 4
words = struct.unpack("<%dI" % n, data[OFF:OFF + 4 * n])
targets = [int(a, 16) for a in sys.argv[1:]]
for t in targets:
    enc = (3 << 26) | ((t & 0x0FFFFFFF) >> 2)
    hits = [BASE + 4 * i for i, w in enumerate(words) if w == enc]
    print("%08X: %d callers: %s" % (t, len(hits), " ".join("%08X" % h for h in hits[:60])))
