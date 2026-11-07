"""Compare every file of a raw MODE2/2352 PS1 image (form 1 user data, 2048 bytes per sector)
with the matching file of an already extracted folder. Read-only."""
import hashlib
import os
import struct
import sys

RAW = 2352


def main(image, folder):
    f = open(image, "rb")

    def user(lba, n=2048, off=24):
        f.seek(lba * RAW + off)
        return f.read(n)

    pvd = user(16)
    files = []

    def walk(extent, length, prefix):
        for s in range((length + 2047) // 2048):
            data = user(extent + s)
            off = 0
            while off < 2048 and data[off]:
                rl = data[off]
                rec = data[off:off + rl]
                ext, ln = struct.unpack_from("<I", rec, 2)[0], struct.unpack_from("<I", rec, 10)[0]
                nl = rec[32]
                name = rec[33:33 + nl]
                su = rec[33 + nl + (1 - nl % 2):rl]
                attr = struct.unpack_from(">H", su, 4)[0] if len(su) >= 14 and su[6:8] == b"XA" else 0
                if name not in (b"\x00", b"\x01"):
                    full = prefix + "/" + name.decode("ascii").split(";")[0]
                    if rec[25] & 2:
                        walk(ext, ln, full)
                    else:
                        files.append((full, ext, ln, attr))
                off += rl

    root = pvd[156:190]
    walk(struct.unpack_from("<I", root, 2)[0], struct.unpack_from("<I", root, 10)[0], "")
    for full, ext, ln, attr in files:
        h = hashlib.sha1()
        left = ln
        lba = ext
        while left > 0:
            chunk = user(lba)[:min(2048, left)]
            h.update(chunk)
            left -= len(chunk)
            lba += 1
        local = os.path.join(folder, full.lstrip("/"))
        if os.path.exists(local):
            data = open(local, "rb").read()
            same = hashlib.sha1(data).hexdigest() == h.hexdigest()
            print(f"{full:28} attr={attr:#06x} iso_size={ln:10} local_size={len(data):10} form1_bytes_equal={same}")
        else:
            print(f"{full:28} attr={attr:#06x} iso_size={ln:10} local=MISSING")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
