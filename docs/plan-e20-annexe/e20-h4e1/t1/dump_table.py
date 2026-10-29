"""dump_table.py (h4e1 T1): writes the 18 bytes of the table 0x800235E0 of ALUN_CD.EXE (France): nine u16 (30, 40, ..., 100 and the sentinel 0xFFFF), as one hexadecimal line,
and prints its decoding, for the test (t1). Read-only on the executable.
usage: python -B dump_table.py PATH_OF_ALUN_CD.EXE OUT_HEX_FILE"""
import hashlib
import struct
import sys

exe = open(sys.argv[1], 'rb').read()
assert hashlib.sha1(exe).hexdigest() == 'a705f8dab665645af5dfaf8fb348c7926b5caa58', 'not the France executable'
text_addr = struct.unpack_from('<I', exe, 0x18)[0]
off = 0x800 + (0x800235E0 - text_addr)
raw = exe[off:off + 18]
assert len(raw) == 18
with open(sys.argv[2], 'w') as f:
    f.write(raw.hex() + '\n')
for i in range(9):
    print(i, struct.unpack_from('<H', raw, 2 * i)[0])
