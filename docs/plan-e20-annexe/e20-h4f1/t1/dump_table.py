"""dump_table.py - E20.h4f1 T1 (t1): the water-1 table of the pilot 0x80035790 read from ALUN_CD.EXE (France) at 0x80023544: records of 14 bytes (u16 tick, then s16 p0, p1, p2, p3, base, duration), three records and the sentinel 0xFFFF.
Writes table_exe.json (the exe's SHA1, the four records). Read-only on the exe; no third-party module. usage: python -B dump_table.py"""
import hashlib
import json
import os
import struct

EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
DATA = open(EXE, "rb").read()
_PC0, _GP0, T_ADDR, _T_SIZE = struct.unpack_from("<IIII", DATA, 0x10)


def u16(address):
    return struct.unpack_from("<H", DATA, 0x800 + (address - T_ADDR))[0]


def s16(address):
    return struct.unpack_from("<h", DATA, 0x800 + (address - T_ADDR))[0]


BASE = 0x80023544
records = []
for i in range(4):
    a = BASE + 14 * i
    records.append([u16(a)] + [s16(a + 2 + 2 * k) for k in range(6)])
out = {"exe_sha1": hashlib.sha1(DATA).hexdigest(), "address": "0x%08X" % BASE, "record_bytes": 14, "fields": ["tick", "p0", "p1", "p2", "p3", "base", "duration"], "records": records}
path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "table_exe.json")
with open(path, "w", newline="\n") as f:
    json.dump(out, f, indent=0)
    f.write("\n")
print(records, "exe sha1", out["exe_sha1"])
