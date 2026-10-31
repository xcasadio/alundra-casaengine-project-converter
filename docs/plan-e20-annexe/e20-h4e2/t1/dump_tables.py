"""dump_tables.py - E20.h4e2 T1 (t1): the two 256-entry s16 tables of C65 read from ALUN_CD.EXE (France): sin256 at 0x800204F0, cos256 at 0x800206F0.
Writes tables_exe.json (the exe's SHA1, the 256 sines, the 256 cosines). Read-only on the exe; no third-party module. usage: python -B dump_tables.py"""
import hashlib
import json
import os
import struct

EXE = r"D:\development\repo\Alundra Remake\Alundra (France)\Alundra (France)_extracted\ALUN_CD.EXE"
DATA = open(EXE, "rb").read()
_PC0, _GP0, T_ADDR, _T_SIZE = struct.unpack_from("<IIII", DATA, 0x10)


def s16(address):
    return struct.unpack_from("<h", DATA, 0x800 + (address - T_ADDR))[0]


sin = [s16(0x800204F0 + 2 * i) for i in range(256)]
cos = [s16(0x800206F0 + 2 * i) for i in range(256)]
out = {"exe_sha1": hashlib.sha1(DATA).hexdigest(), "sin_address": "0x800204F0", "cos_address": "0x800206F0", "sin": sin, "cos": cos}
path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "tables_exe.json")
with open(path, "w", newline="\n") as f:
    json.dump(out, f, indent=0)
    f.write("\n")
print("sin[0..8]", sin[:9], "cos[0..8]", cos[:9], "exe sha1", out["exe_sha1"])
