"""Count, per sector form, the Mode 2 sectors of a raw 2352 image whose stored EDC matches, differs, or is zero.

A Mode 2 sector whose two subheader copies (bytes 16-19 and 20-23) differ is counted as "undetermined" and not
checked. Sectors whose header MSF (BCD) differs from LBA + 150 are counted apart, without reclassifying them.

EDC as in pcsx-redux third_party/iec-60908b (MIT): CRC-32, polynomial 0x8001801b, reflected table, init 0,
computed over the subheader and the user data (2048 + 8 bytes for Form 1, 2324 + 8 for Form 2), stored
little-endian right after. Read-only. ECC is not checked here.
"""
import os
import sys
from multiprocessing import Pool

RAW = 2352
SYNC = bytes([0x00] + [0xFF] * 10 + [0x00])


def make_table():
    poly = 0xD8018001  # 0x8001801b reflected
    table = []
    for i in range(256):
        c = i
        for _ in range(8):
            c = (c >> 1) ^ poly if c & 1 else c >> 1
        table.append(c)
    return table


TABLE = make_table()


def edc(data):
    crc = 0
    t = TABLE
    for b in data:
        crc = t[(crc ^ b) & 0xFF] ^ (crc >> 8)
    return crc


def bcd(v):
    return ((v // 10) << 4) | (v % 10)


def bcd_msf(n):
    return bytes([bcd(n // 4500), bcd((n // 75) % 60), bcd(n % 75)])


def header_msf(s):
    return s[12:15]


def work(args):
    path, start, count = args
    counts = {}
    with open(path, "rb") as f:
        f.seek(start * RAW)
        for _ in range(count):
            s = f.read(RAW)
            if len(s) < RAW:
                break
            lba = (f.tell() // RAW) - 1
            if s[0:12] == SYNC and header_msf(s) != bcd_msf(lba + 150):
                counts["header-msf-mismatch"] = counts.get("header-msf-mismatch", 0) + 1
            if s[0:12] != SYNC:
                key = "no-sync"
            elif s[15] != 2:
                key = f"mode{s[15]}"
            elif s[16:20] != s[20:24]:
                key = "undetermined"
            else:
                form2 = s[18] & 0x20
                n = 2332 if form2 else 2056
                stored = int.from_bytes(s[16 + n:16 + n + 4], "little")
                name = "form2" if form2 else "form1"
                if form2 and stored == 0:
                    key = f"{name}-absent"
                else:
                    key = f"{name}-{'good' if edc(s[16:16 + n]) == stored else 'bad'}"
            counts[key] = counts.get(key, 0) + 1
    return counts


def main(path):
    total = os.path.getsize(path) // RAW
    chunks = 16
    step = (total + chunks - 1) // chunks
    jobs = [(path, i * step, min(step, total - i * step)) for i in range(chunks) if i * step < total]
    merged = {}
    with Pool() as pool:
        for c in pool.map(work, jobs):
            for k, v in c.items():
                merged[k] = merged.get(k, 0) + v
    print(path)
    print("sectors", total)
    for k in sorted(merged):
        print(f"  {k}: {merged[k]}")


if __name__ == "__main__":
    main(sys.argv[1])
