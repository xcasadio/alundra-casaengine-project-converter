"""Read-only probe of a PS1 raw MODE2/2352 image: ISO 9660 tree, XA attributes, sector forms per file."""
import struct
import sys
from collections import Counter

RAW = 2352
SYNC = bytes([0x00] + [0xFF] * 10 + [0x00])


def main(path):
    f = open(path, "rb")
    f.seek(0, 2)
    size = f.tell()
    print(f"image: {path}\nbytes: {size}  %2352={size % RAW}  %2048={size % 2048}  sectors={size // RAW}")
    total = size // RAW

    def raw(lba):
        f.seek(lba * RAW)
        return f.read(RAW)

    def form1(lba):
        return raw(lba)[24:24 + 2048]

    pvd = form1(16)
    print("PVD id:", pvd[0:6], "system:", pvd[8:40].decode("ascii", "replace").strip(),
          "volume:", pvd[40:72].decode("ascii", "replace").strip())
    vol_space = struct.unpack_from("<I", pvd, 80)[0]
    block = struct.unpack_from("<H", pvd, 128)[0]
    pt_size = struct.unpack_from("<I", pvd, 132)[0]
    pt_l = struct.unpack_from("<I", pvd, 140)[0]
    print(f"volume space={vol_space} block={block} path table size={pt_size} L@{pt_l}")
    print("CD-XA001 marker at 1024:", pvd[1024:1032])
    # descriptor set terminator / other descriptors
    for lba in range(17, 24):
        d = form1(lba)
        print(f"  VD lba {lba}: type={d[0]} id={d[1:6]}")
        if d[0] == 255:
            break

    root = pvd[156:156 + 34]
    files = []

    def walk(extent, length, prefix):
        nsec = (length + 2047) // 2048
        for s in range(nsec):
            data = form1(extent + s)
            off = 0
            while off < 2048:
                rl = data[off]
                if rl == 0:
                    break
                rec = data[off:off + rl]
                ext = struct.unpack_from("<I", rec, 2)[0]
                ln = struct.unpack_from("<I", rec, 10)[0]
                flags = rec[25]
                nl = rec[32]
                name = rec[33:33 + nl]
                su_start = 33 + nl + (1 - nl % 2)
                su = rec[su_start:rl]
                xa = None
                if len(su) >= 14 and su[6:8] == b"XA":
                    attr = struct.unpack_from(">H", su, 4)[0]
                    xa = (attr, su[8])
                if name not in (b"\x00", b"\x01"):
                    n = name.decode("ascii", "replace")
                    full = prefix + "/" + n
                    files.append((full, ext, ln, flags, xa, su[14:] if len(su) > 14 else b""))
                    if flags & 2:
                        walk(ext, ln, full)
                off += rl

    walk(struct.unpack_from("<I", root, 2)[0], struct.unpack_from("<I", root, 10)[0], "")

    covered = set()
    print(f"\n{'path':40} {'lba':>7} {'size':>10} {'sec':>6} {'xa_attr':>8} {'fn':>3}  forms / channels / sync-mode issues")
    for full, ext, ln, flags, xa, extra in files:
        if flags & 2:
            print(f"{full:40} {ext:7} {ln:10} {'dir':>6} {hex(xa[0]) if xa else '-':>8}")
            for s in range((ln + 2047) // 2048):
                covered.add(ext + s)
            continue
        nsec_2048 = (ln + 2047) // 2048
        attr = xa[0] if xa else 0
        # form2 interleaved files: size is reported as nsec*2048 by convention
        forms = Counter()
        chans = Counter()
        bad = 0
        for s in range(nsec_2048):
            r = raw(ext + s)
            covered.add(ext + s)
            if r[0:12] != SYNC or r[15] != 2:
                bad += 1
            sub = r[16:20]
            forms["F2" if sub[2] & 0x20 else "F1"] += 1
            chans[(sub[0], sub[1])] += 1
        print(f"{full:40} {ext:7} {ln:10} {nsec_2048:6} {hex(attr):>8} {xa[1] if xa else '-':>3}  "
              f"{dict(forms)} ch={len(chans)} bad={bad} extra_su={extra.hex() if extra else ''}")

    # sectors not covered by system area / descriptors / directories / files
    uncovered = [l for l in range(24, min(total, vol_space)) if l not in covered]
    # path table sectors are part of metadata too
    print(f"\ntotal sectors={total} volume space={vol_space} files+dirs covered={len(covered)} "
          f"uncovered in [24, volume)={len(uncovered)}")
    if uncovered:
        runs = []
        start = prev = uncovered[0]
        for l in uncovered[1:]:
            if l != prev + 1:
                runs.append((start, prev))
                start = l
            prev = l
        runs.append((start, prev))
        print("uncovered runs (first 20):", runs[:20])
    tail = total - vol_space
    print("sectors after volume space:", tail)
    if tail > 0:
        r = raw(vol_space)
        print("first tail sector sync ok:", r[0:12] == SYNC, "mode:", r[15], "sub:", r[16:20].hex())


if __name__ == "__main__":
    main(sys.argv[1])
