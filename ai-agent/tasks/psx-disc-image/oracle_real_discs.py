"""Independent oracle for the PS1 disc images used by the PsxDiscImage acceptance tests (plan task T5.1).

Written from the formats and from the reference C code (pcsx-redux third_party/iec-60908b edcecc.c and tables.c, MIT),
never from the C# library. Read-only on the images. Python standard library only; run with `python -I`.

Usage:
  python -I oracle_real_discs.py --paths real-disc-paths.json --out real-discs.json [--only alundra-fr,ff7-us-d1]
  python -I oracle_real_discs.py --selftest [--paths real-disc-paths.json --only alundra-fr]

Input: JSON object id -> absolute path (a .cue file, or a folder for an extracted tree).
Output: one JSON document, sorted keys, sorted lists; only numbers, names and hashes (no disc content).

Per image, for the data track (track 1, which must be MODE2/2352 at INDEX 01 00:00:00 of the first FILE):
  * sector classification with the rules of the library (no sync, mode 1, mode 2 Form 1 / Form 2, mode 2 with two
    different subheader copies = undetermined, unknown mode), header-MSF mismatches (MSF != LBA + 150, BCD);
  * EDC good/bad/absent and ECC (P and Q) good/bad per form, "not checked" for every other kind;
  * the ISO 9660 tree: per file LBA, size, XA attributes and file number, classification counts, SHA-1 of the user-data
    stream (2048 bytes per sector, bytes 24..2071 for any mode 2 sector, 16..2063 for mode 1, cut at the ISO size;
    null with a reason when the library would throw) and SHA-1 of the raw-sector stream (ceil(size/2048) * 2352 bytes).
For a folder id: size and SHA-1 of every file. When "<id>-extracted" is in the paths file, the image entry also gets an
"extracted_comparison" of its ISO files against that folder.
"""
import argparse
import hashlib
import importlib.util
import json
import math
import multiprocessing
import os
import random
import re
import struct
import sys
import time
from operator import itemgetter

sys.dont_write_bytecode = True

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = 2352
USER = 2048
SYNC = bytes([0x00] + [0xFF] * 10 + [0x00])
MAX_FRAMES = (99 * 60 + 59) * 75 + 74
BAD_LBA_CAP = 50
TABLES_C = "D:/development/repo/pcsx-redux/third_party/iec-60908b/tables.c"


def _load_edc_count():
    spec = importlib.util.spec_from_file_location("edc_count", os.path.join(HERE, "edc_count.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


edc = _load_edc_count().edc  # CRC-32 poly 0x8001801b reflected, init 0, as edc_count.py


# --------------------------------------------------------------------------------------------- GF(2^8) tables

def _build_mul2():
    return bytes(((x << 1) ^ 0x11D) & 0xFF if x & 0x80 else x << 1 for x in range(256))


def _build_div3(mul2):
    t = bytearray(256)
    for x in range(256):
        t[mul2[x] ^ x] = x
    return bytes(t)


MUL2 = _build_mul2()
DIV3 = _build_div3(MUL2)

# Q diagonals: index of byte j of line i, j-major so that line-column j is a contiguous slice of 52 gathered bytes.
Q_INDEX = [((44 * j + 43 * (i // 2)) % 1118) * 2 + (i & 1) for j in range(43) for i in range(52)]
Q_GET = itemgetter(*Q_INDEX)


def parity_fast(sector):
    """P and Q parity (276 bytes: P low 86, P high 86, Q low 52, Q high 52) of a Mode 2 Form 1 sector, with the four
    header bytes taken as zero and Q computed over the recomputed P (edcecc.c). Vectorised across the parity columns."""
    d = b"\x00\x00\x00\x00" + sector[16:2076]  # ecc_data[0..2063]
    hi = 0
    lo = bytes(86)
    for j in range(24):
        c = int.from_bytes(d[86 * j:86 * j + 86], "little")
        hi ^= c
        lo = (int.from_bytes(lo, "little") ^ c).to_bytes(86, "little").translate(MUL2)
    p_low = (int.from_bytes(lo.translate(MUL2), "little") ^ hi).to_bytes(86, "little").translate(DIV3)
    p_high = (hi ^ int.from_bytes(p_low, "little")).to_bytes(86, "little")

    g = bytes(Q_GET(d + p_low + p_high))
    hi = 0
    lo = bytes(52)
    for j in range(43):
        c = int.from_bytes(g[52 * j:52 * j + 52], "little")
        hi ^= c
        lo = (int.from_bytes(lo, "little") ^ c).to_bytes(52, "little").translate(MUL2)
    q_low = (int.from_bytes(lo.translate(MUL2), "little") ^ hi).to_bytes(52, "little").translate(DIV3)
    q_high = (hi ^ int.from_bytes(q_low, "little")).to_bytes(52, "little")
    return p_low + p_high + q_low + q_high


def parity_ref(sector, mul2=MUL2, div3=DIV3):
    """Straightforward per-byte port of edcecc.c (long division variant): the reference for --selftest."""
    ecc_data = bytearray(sector[12:])
    ecc_data[0:4] = b"\x00\x00\x00\x00"
    for i in range(86):
        ecc = 0
        for j in range(24):
            coeff = ecc_data[86 * j + i]
            ecc = mul2[(ecc & 0xFF) ^ coeff] | ((ecc & 0xFF00) ^ (coeff << 8))
        ecc_high = ecc >> 8
        ecc_low = div3[mul2[ecc & 0xFF] ^ ecc_high]
        ecc_high ^= ecc_low
        ecc_data[24 * 86 + i] = ecc_low
        ecc_data[25 * 86 + i] = ecc_high
    for i in range(52):
        ecc = 0
        for j in range(43):
            l = ((44 * j + 43 * (i // 2)) % 1118) * 2 + (i & 1)
            coeff = ecc_data[l]
            ecc = mul2[(ecc & 0xFF) ^ coeff] | ((ecc & 0xFF00) ^ (coeff << 8))
        ecc_high = ecc >> 8
        ecc_low = div3[mul2[ecc & 0xFF] ^ ecc_high]
        ecc_high ^= ecc_low
        ecc_data[43 * 26 * 2 + i] = ecc_low
        ecc_data[44 * 26 * 2 + i] = ecc_high
    return bytes(ecc_data[2064:2340])


# ------------------------------------------------------------------------------------------- sector classification

def _bcd(v):
    return ((v // 10) << 4) | (v % 10)


def expected_msf(lba):
    frames = lba + 150
    if frames < 0 or frames > MAX_FRAMES:
        return None
    return bytes((_bcd(frames // 4500), _bcd(frames // 75 % 60), _bcd(frames % 75)))


KINDS = ("no_sync", "mode1", "mode2_form1", "mode2_form2", "mode2_undetermined", "unknown_mode")


def classify(s, lba):
    """(kind, header_msf_mismatch) of a raw 2352-byte sector."""
    if s[:12] != SYNC:
        return "no_sync", False
    mismatch = s[12:15] != expected_msf(lba)
    mode = s[15]
    if mode == 1:
        return "mode1", mismatch
    if mode == 2:
        if s[16:20] != s[20:24]:
            return "mode2_undetermined", mismatch
        return ("mode2_form2" if s[18] & 0x20 else "mode2_form1"), mismatch
    return "unknown_mode", mismatch


# ------------------------------------------------------------------------------------------------------ workers

def track_job(args):
    """Classification and EDC/ECC counts of sectors [lba, lba + count) of a file where sector n sits at n * 2352."""
    path, lba0, count = args
    c = {}
    bad = {"form1_edc_bad": [], "form1_ecc_bad": [], "form2_edc_bad": [], "msf_mismatch": []}

    def add(key, n=1):
        c[key] = c.get(key, 0) + n

    with open(path, "rb") as f:
        f.seek(lba0 * RAW)
        block = 256
        done = 0
        while done < count:
            k = min(block, count - done)
            buf = f.read(k * RAW)
            if len(buf) != k * RAW:
                raise IOError(f"{path}: short read at sector {lba0 + done}")
            for n in range(k):
                lba = lba0 + done + n
                s = buf[n * RAW:(n + 1) * RAW]
                kind, mismatch = classify(s, lba)
                add(kind)
                if mismatch:
                    add("header_msf_mismatch")
                    if len(bad["msf_mismatch"]) < BAD_LBA_CAP:
                        bad["msf_mismatch"].append(lba)
                if kind == "mode2_form1":
                    stored = int.from_bytes(s[2072:2076], "little")
                    if edc(s[16:2072]) == stored:
                        add("form1_edc_good")
                    else:
                        add("form1_edc_bad")
                        if len(bad["form1_edc_bad"]) < BAD_LBA_CAP:
                            bad["form1_edc_bad"].append(lba)
                    if parity_fast(s) == s[2076:2352]:
                        add("form1_ecc_good")
                    else:
                        add("form1_ecc_bad")
                        if len(bad["form1_ecc_bad"]) < BAD_LBA_CAP:
                            bad["form1_ecc_bad"].append(lba)
                elif kind == "mode2_form2":
                    stored = int.from_bytes(s[2348:2352], "little")
                    if stored == 0:
                        add("form2_edc_absent")
                    elif edc(s[16:2348]) == stored:
                        add("form2_edc_good")
                    else:
                        add("form2_edc_bad")
                        if len(bad["form2_edc_bad"]) < BAD_LBA_CAP:
                            bad["form2_edc_bad"].append(lba)
                else:
                    add("not_checked")
            done += k
    return c, bad


def file_job(args):
    """Classification counts and the two SHA-1 of one ISO file (extent [lba, lba + ceil(size/2048)))."""
    key, path, lba, size, track_len = args
    n = (size + USER - 1) // USER
    counts = {}
    res = {"key": key, "user_sha1": None, "user_sha1_error": None, "raw_sha1": None, "raw_sha1_error": None}
    if n == 0:
        res["user_sha1"] = res["raw_sha1"] = hashlib.sha1().hexdigest()
        res["counts"] = counts
        return res
    if lba < 0 or lba + n > track_len:
        why = f"extent LBA {lba}..{lba + n - 1} is outside data track 1 ({track_len} sectors)"
        res["user_sha1_error"] = res["raw_sha1_error"] = why
        res["counts"] = counts
        return res
    user = hashlib.sha1()
    raw = hashlib.sha1()
    user_err = None
    remaining = size
    with open(path, "rb") as f:
        f.seek(lba * RAW)
        block = 256
        done = 0
        while done < n:
            k = min(block, n - done)
            buf = f.read(k * RAW)
            if len(buf) != k * RAW:
                raise IOError(f"{path}: short read at sector {lba + done}")
            raw.update(buf)
            for i in range(k):
                s = buf[i * RAW:(i + 1) * RAW]
                kind, mismatch = classify(s, lba + done + i)
                counts[kind] = counts.get(kind, 0) + 1
                if mismatch:
                    counts["header_msf_mismatch"] = counts.get("header_msf_mismatch", 0) + 1
                if user_err is None:
                    if kind in ("mode2_form1", "mode2_form2", "mode2_undetermined"):
                        start = 24
                    elif kind == "mode1":
                        start = 16
                    else:
                        user_err = f"LBA {lba + done + i}: sector kind {kind} has no user-data window"
                        start = None
                    if start is not None:
                        take = min(USER, remaining)
                        user.update(s[start:start + take])
                        remaining -= take
            done += k
    res["raw_sha1"] = raw.hexdigest()
    if user_err is None:
        res["user_sha1"] = user.hexdigest()
    else:
        res["user_sha1_error"] = user_err
    res["counts"] = counts
    return res


def hash_job(args):
    key, path = args
    h = hashlib.sha1()
    size = 0
    with open(path, "rb") as f:
        while True:
            b = f.read(1 << 20)
            if not b:
                break
            h.update(b)
            size += len(b)
    return key, size, h.hexdigest()


# ------------------------------------------------------------------------------------------------------ cue sheet

def parse_cue(cue_path):
    """Minimal cue parser: FILE / TRACK / INDEX / PREGAP / POSTGAP; everything else is ignored."""
    with open(cue_path, "r", encoding="utf-8-sig") as fh:
        text = fh.read()
    files = []
    track = None
    for ln, line in enumerate(text.splitlines(), 1):
        line = line.strip()
        if not line:
            continue
        word = line.split(None, 1)[0].upper()
        if word == "FILE":
            m = re.match(r'FILE\s+(?:"([^"]*)"|(\S+))\s+(\S+)\s*$', line, re.I)
            if not m:
                raise ValueError(f"{cue_path}:{ln}: cannot parse FILE")
            files.append({"name": m.group(1) if m.group(1) is not None else m.group(2),
                          "type": m.group(3).upper(), "tracks": []})
            track = None
        elif word == "TRACK":
            m = re.match(r"TRACK\s+(\d+)\s+(\S+)\s*$", line, re.I)
            if not m or not files:
                raise ValueError(f"{cue_path}:{ln}: cannot parse TRACK")
            track = {"number": int(m.group(1)), "mode": m.group(2).upper(), "indices": [], "pregap": 0, "postgap": 0}
            files[-1]["tracks"].append(track)
        elif word in ("INDEX", "PREGAP", "POSTGAP"):
            m = re.match(r"(INDEX\s+(\d+)|PREGAP|POSTGAP)\s+(\d+):(\d+):(\d+)\s*$", line, re.I)
            if not m or track is None:
                raise ValueError(f"{cue_path}:{ln}: cannot parse {word}")
            frames = (int(m.group(3)) * 60 + int(m.group(4))) * 75 + int(m.group(5))
            if word == "INDEX":
                track["indices"].append((int(m.group(2)), frames))
            elif word == "PREGAP":
                track["pregap"] = frames
            else:
                track["postgap"] = frames
    return files


def compute_layout(files, sizes):
    """Track table with the cueparser rules (disc.h, cueparser.c:492-599): sectors count from the start of the first
    FILE, a PREGAP command adds sectors stored nowhere, the first INDEX of a FILE cuts the sectors before it off."""
    def file_sector_size(f):
        return 2048 if f["tracks"][0]["mode"] == "MODE1/2048" else RAW

    def advance(sector, nbytes, ssize):
        return sector + nbytes // ssize + (1 if nbytes % ssize else 0)

    tracks = []
    sector = 0
    cutting = 0
    cur_size = 0
    prev_size = 0
    cur_ss = RAW
    prev_ss = RAW
    for fi, f in enumerate(files):
        prev_size, prev_ss = cur_size, cur_ss
        cur_size = sizes[fi]
        cur_ss = file_sector_size(f)
        for ti, t in enumerate(f["tracks"]):
            if ti == 0:
                sector = advance(sector, prev_size, prev_ss)
            idx = {}
            maxn = max(n for n, _ in t["indices"])
            file_offset = 0
            for k, (num, frames) in enumerate(t["indices"]):
                if ti == 0 and k == 0:
                    if frames * cur_ss > cur_size:
                        raise ValueError(f"track {t['number']}: INDEX past the end of its FILE")
                    cutting = frames
                    cur_size -= frames * cur_ss
                position = sector + frames - cutting
                idx[num] = position
                if k == 0 and num == 1:
                    idx[0] = position
                    idx[1] = position + t["pregap"]
                    file_offset = idx[1] - frames
                    sector += t["pregap"]
                elif num == 0:
                    file_offset = position - frames
            tracks.append({"number": t["number"], "mode": t["mode"], "file": fi, "sector_size": cur_ss,
                           "indices": [idx.get(n, 0) for n in range(maxn + 1)], "file_offset": file_offset,
                           "pregap_stored": any(n == 0 for n, _ in t["indices"]), "postgap": t["postgap"]})
    for i in range(1, len(tracks)):
        tracks[i - 1]["length"] = tracks[i]["indices"][0] - tracks[i - 1]["indices"][0]
    sector = advance(sector, cur_size, cur_ss)
    tracks[-1]["length"] = sector - tracks[-1]["indices"][0]
    return tracks, sector


# ----------------------------------------------------------------------------------------------------- ISO 9660

class LibraryWouldThrow(Exception):
    """A read or a structure for which the C# library raises; the oracle records the reason."""


class TrackReader:
    def __init__(self, path, track_len):
        self.f = open(path, "rb")
        self.track_len = track_len

    def user_data(self, lba):
        if lba < 0 or lba >= self.track_len:
            raise LibraryWouldThrow(f"LBA {lba} lies outside the data track ({self.track_len} sectors)")
        self.f.seek(lba * RAW)
        s = self.f.read(RAW)
        kind, _ = classify(s, lba)
        if kind in ("mode2_form1", "mode2_form2", "mode2_undetermined"):
            return s[24:24 + USER]
        if kind == "mode1":
            return s[16:16 + USER]
        raise LibraryWouldThrow(f"LBA {lba}: sector kind {kind} cannot be read as user data")


def _latin1(b):
    return b.decode("latin-1")


def _xa(rec, name_len):
    start = 33 + name_len + (1 if name_len % 2 == 0 else 0)
    if start + 14 > len(rec) or rec[start + 6] != ord("X") or rec[start + 7] != ord("A"):
        return None
    group, user, attr = struct.unpack_from(">HHH", rec, start)
    return {"group": group, "user": user, "attributes": attr, "file_number": rec[start + 8]}


def read_iso(reader):
    """Walk the ISO 9660 tree of the data track like the library does; returns (volume, directories, files)."""
    pvd = None
    root = None
    lba = 16
    while True:
        if lba >= reader.track_len:
            raise LibraryWouldThrow("no volume descriptor set terminator before the end of the data track")
        sec = reader.user_data(lba)
        if sec[1:6] != b"CD001":
            raise LibraryWouldThrow(f"LBA {lba} is not a volume descriptor (no CD001)")
        if sec[0] == 255:
            if pvd is None:
                raise LibraryWouldThrow("volume descriptor set ends without a primary volume descriptor")
            break
        if sec[0] == 1 and pvd is None:
            block = struct.unpack_from("<H", sec, 128)[0]
            if block != USER:
                raise LibraryWouldThrow(f"logical block size {block}")
            pvd = {"lba": lba, "system_id": _latin1(sec[8:40]).rstrip(" \0"), "volume_id": _latin1(sec[40:72]).rstrip(" \0"),
                   "volume_space_size": struct.unpack_from("<I", sec, 80)[0], "block_size": block,
                   "has_xa_marker": sec[1024:1032] == b"CD-XA001"}
            root = sec[156:190]
        lba += 1
    if root[0] < 34 or not root[25] & 2:
        raise LibraryWouldThrow("malformed root directory record")
    root_lba = struct.unpack_from("<I", root, 2)[0]
    root_size = struct.unpack_from("<I", root, 10)[0]

    directories = []
    files = []
    visited = {root_lba}
    queue = [("/", root_lba, root_size)]
    qi = 0
    while qi < len(queue):
        dpath, dlba, dsize = queue[qi]
        qi += 1
        if dsize == 0:
            raise LibraryWouldThrow(f'directory "{dpath}" has a size of 0')
        for i in range((dsize + USER - 1) // USER):
            sec = reader.user_data(dlba + i)
            end = min(USER, dsize - i * USER)
            off = 0
            while off < end:
                length = sec[off]
                if length == 0:
                    break
                if length < 33 or off + length > end:
                    raise LibraryWouldThrow(f'directory "{dpath}": bad record length {length} at byte {off} of sector {i}')
                rec = sec[off:off + length]
                off += length
                nl = rec[32]
                if 33 + nl > len(rec):
                    raise LibraryWouldThrow(f'directory "{dpath}": identifier overruns the record')
                ident = rec[33:33 + nl]
                if nl == 1 and ident[0] <= 1:
                    continue
                raw_name = _latin1(ident)
                where = ("" if dpath == "/" else dpath) + "/" + raw_name
                flags = rec[25]
                if flags & 0x80:
                    raise LibraryWouldThrow(f'"{where}" has the multi-extent flag')
                if rec[1] != 0:
                    raise LibraryWouldThrow(f'"{where}" has an extended attribute record')
                is_dir = bool(flags & 2)
                elba = struct.unpack_from("<I", rec, 2)[0]
                esize = struct.unpack_from("<I", rec, 10)[0]
                name, version = raw_name, None
                semi = raw_name.rfind(";")
                if not is_dir and semi >= 0:
                    name = raw_name[:semi]
                    tail = raw_name[semi + 1:]
                    if not re.fullmatch(r"\s*[+-]?\d+\s*", tail):
                        raise LibraryWouldThrow(f'"{where}": the version after ";" is not a number')
                    version = int(tail)
                path = ("" if dpath == "/" else dpath) + "/" + name
                xa = _xa(rec, nl)
                if is_dir:
                    if elba in visited:
                        raise LibraryWouldThrow(f'directory "{path}": extent {elba} already visited')
                    visited.add(elba)
                    directories.append({"path": path, "lba": elba, "size": esize, "xa": xa})
                    queue.append((path, elba, esize))
                else:
                    files.append({"path": path, "name": name, "version": version, "lba": elba, "size": esize,
                                  "sectors": (esize + USER - 1) // USER, "xa": xa})
    return pvd, directories, files


# ----------------------------------------------------------------------------------------------------- per image

def split_counts(c):
    out = {k: c.get(k, 0) for k in KINDS}
    out["header_msf_mismatch"] = c.get("header_msf_mismatch", 0)
    return out


def folder_files(folder):
    out = []
    for root, _dirs, names in os.walk(folder):
        for n in names:
            full = os.path.join(root, n)
            out.append((os.path.relpath(full, folder).replace("\\", "/"), full))
    out.sort()
    return out


def oracle_image(pool, image_id, cue_path, chunk):
    t0 = time.time()
    folder = os.path.dirname(os.path.abspath(cue_path))
    sheet = parse_cue(cue_path)
    for f in sheet:
        if f["type"] != "BINARY":
            raise ValueError(f"{image_id}: FILE {f['name']} has type {f['type']}, expected BINARY")
    paths = [os.path.join(folder, f["name"]) for f in sheet]
    sizes = [os.path.getsize(p) for p in paths]
    for p, s in zip(paths, sizes):
        if s % RAW:
            raise ValueError(f"{image_id}: {p} is not a multiple of 2352 bytes")
    tracks, layout_total = compute_layout(sheet, sizes)
    t1 = tracks[0]
    if not (t1["number"] == 1 and t1["mode"] == "MODE2/2352" and t1["file"] == 0 and t1["indices"][0] == 0
            and t1["indices"][1] == 0 and t1["file_offset"] == 0):
        raise ValueError(f"{image_id}: track 1 is not MODE2/2352 at INDEX 01 00:00:00 of the first FILE: {t1}")
    track_len = t1["length"]
    if track_len * RAW > sizes[0]:
        raise ValueError(f"{image_id}: data track ({track_len} sectors) does not fit in its FILE")
    data_file = paths[0]

    # whole data track: classification and EDC/ECC
    jobs = [(data_file, s, min(chunk, track_len - s)) for s in range(0, track_len, chunk)]
    total = {}
    bad = {"form1_edc_bad": [], "form1_ecc_bad": [], "form2_edc_bad": [], "msf_mismatch": []}
    async_track = pool.map_async(track_job, jobs, chunksize=1)

    # ISO tree (main process, a few sectors)
    iso = {"error": None, "volume": None, "directories": [], "files": []}
    file_results = {}
    try:
        reader = TrackReader(data_file, track_len)
        pvd, dirs, files = read_iso(reader)
        reader.f.close()
        iso["volume"] = pvd
        iso["directories"] = sorted(dirs, key=lambda d: (d["path"], d["lba"]))
        order = sorted(range(len(files)), key=lambda i: -files[i]["size"])
        fjobs = [(i, data_file, files[i]["lba"], files[i]["size"], track_len) for i in order]
        for r in pool.imap_unordered(file_job, fjobs, chunksize=4):
            file_results[r["key"]] = r
        for i, f in enumerate(files):
            r = file_results[i]
            f.update(split_counts(r["counts"]))
            f["user_sha1"], f["user_sha1_error"] = r["user_sha1"], r["user_sha1_error"]
            f["raw_sha1"], f["raw_sha1_error"] = r["raw_sha1"], r["raw_sha1_error"]
        iso["files"] = sorted(files, key=lambda f: (f["path"], -1 if f["version"] is None else f["version"], f["lba"]))
    except LibraryWouldThrow as e:
        iso["error"] = str(e)

    for c, b in async_track.get():
        for k, v in c.items():
            total[k] = total.get(k, 0) + v
        for k in bad:
            bad[k].extend(b[k])
    for k in bad:
        bad[k] = sorted(bad[k])[:BAD_LBA_CAP]

    g = lambda k: total.get(k, 0)
    nc = g("not_checked")
    check = {
        "form1": {"edc": {"good": g("form1_edc_good"), "bad": g("form1_edc_bad"), "absent": 0},
                  "ecc": {"good": g("form1_ecc_good"), "bad": g("form1_ecc_bad")}},
        "form2": {"edc": {"good": g("form2_edc_good"), "bad": g("form2_edc_bad"), "absent": g("form2_edc_absent")},
                  "ecc_not_applicable": g("mode2_form2")},
        "not_checked": nc,
        "edc_totals": {"good": g("form1_edc_good") + g("form2_edc_good"), "bad": g("form1_edc_bad") + g("form2_edc_bad"),
                       "absent": g("form2_edc_absent"), "not_checked": nc},
        "ecc_totals": {"good": g("form1_ecc_good"), "bad": g("form1_ecc_bad"), "not_applicable": g("mode2_form2"),
                       "not_checked": nc},
        "first_bad_lbas": bad,
    }
    return {
        "cue": os.path.basename(cue_path),
        "image_files": [{"name": f["name"], "bytes": s, "sectors": s // RAW} for f, s in zip(sheet, sizes)],
        "file_sectors": sum(sizes) // RAW,
        "layout_total_sectors": layout_total,
        "tracks": [{"number": t["number"], "mode": t["mode"], "file": t["file"], "stored_sector_size": t["sector_size"],
                    "index0": t["indices"][0], "index1": t["indices"][1], "length": t["length"],
                    "pregap_stored": t["pregap_stored"]} for t in tracks],
        "data_track": {"number": 1, "first_lba": 0, "sectors": track_len, "classification": split_counts(total),
                       "check": check},
        "iso9660": iso,
    }


def oracle_folder(pool, folder):
    items = folder_files(folder)
    res = {}
    for key, size, sha in pool.imap_unordered(hash_job, items, chunksize=2):
        res[key] = (size, sha)
    return {"files": [{"path": k, "bytes": res[k][0], "sha1": res[k][1]} for k in sorted(res)]}


def compare_extracted(image_entry, folder_entry):
    local = {f["path"].lower(): f for f in folder_entry["files"]}
    rows = []
    for f in image_entry["iso9660"]["files"]:
        rel = f["path"].lstrip("/").lower()
        l = local.get(rel)
        rows.append({"path": f["path"], "iso_size": f["size"],
                     "local_bytes": None if l is None else l["bytes"],
                     "user_sha1_equal": None if l is None or f["user_sha1"] is None else l["sha1"] == f["user_sha1"]})
    return {"files": rows, "all_equal": all(r["user_sha1_equal"] is True for r in rows) and bool(rows)}


# ---------------------------------------------------------------------------------------------------- selftest

def parse_c_table(text, name):
    m = re.search(r"\b" + name + r"\[256\]\s*=\s*\{(.*?)\};", text, re.S)
    if not m:
        return None
    vals = [int(x, 16) for x in re.findall(r"0x[0-9a-fA-F]+", m.group(1))]
    return bytes(vals) if len(vals) == 256 else None


def selftest(paths_file, only):
    ok = True
    if os.path.exists(TABLES_C):
        with open(TABLES_C, "r", encoding="utf-8", errors="replace") as fh:
            text = fh.read()
        for name, mine in (("gf_mul2_table", MUL2), ("gf_div3_table", DIV3)):
            ref = parse_c_table(text, name)
            same = ref == mine
            print(f"selftest: {name} equals tables.c: {same}")
            ok &= same
    else:
        print("selftest: tables.c not found, table check skipped")
    rng = random.Random(12345)
    n = 0
    for _ in range(300):
        s = bytearray(rng.randbytes(RAW))
        s[:12] = SYNC
        s[15] = 2
        if parity_fast(bytes(s)) != parity_ref(bytes(s)):
            ok = False
            print("selftest: MISMATCH on a random sector")
            break
        n += 1
    print(f"selftest: {n} random sectors: vectorised parity == per-byte reference")
    if paths_file and only:
        with open(paths_file, "r", encoding="utf-8") as fh:
            paths = json.load(fh)
        for image_id in only:
            cue = paths[image_id]
            sheet = parse_cue(cue)
            data_file = os.path.join(os.path.dirname(os.path.abspath(cue)), sheet[0]["name"])
            same = good = bad_ = form1 = 0
            with open(data_file, "rb") as f:
                lba = 0
                while form1 < 400:
                    s = f.read(RAW)
                    if len(s) < RAW:
                        break
                    if classify(s, lba)[0] == "mode2_form1" and lba % 7 == 0:
                        form1 += 1
                        a, b = parity_fast(s), parity_ref(s)
                        same += a == b
                        good += a == s[2076:2352]
                        # a corrupted copy must also agree and must not match the stored parity
                        t = bytearray(s)
                        t[100 + lba % 1000] ^= 0x5A
                        t = bytes(t)
                        a2, b2 = parity_fast(t), parity_ref(t)
                        same += a2 == b2
                        bad_ += a2 != t[2076:2352]
                    lba += 1
            print(f"selftest: {image_id}: {form1} real Form 1 sectors: fast == reference {same}/{2 * form1}, "
                  f"stored parity matched {good}/{form1}, corrupted copy detected {bad_}/{form1}")
            ok &= same == 2 * form1 and good == form1 and bad_ == form1 and form1 > 0
    print("selftest:", "OK" if ok else "FAILED")
    return 0 if ok else 1


# ------------------------------------------------------------------------------------------------------- main

def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--paths", help="JSON object id -> absolute path")
    ap.add_argument("--out", help="output JSON path")
    ap.add_argument("--only", help="comma-separated ids to process")
    ap.add_argument("--selftest", action="store_true")
    ap.add_argument("--workers", type=int, default=0, help="processes (default: cpu count)")
    ap.add_argument("--chunk", type=int, default=512, help="sectors per job over the data track")
    a = ap.parse_args()
    only = [x for x in a.only.split(",") if x] if a.only else []
    if a.selftest:
        return selftest(a.paths, only)
    if not a.paths or not a.out:
        ap.error("--paths and --out are required")
    with open(a.paths, "r", encoding="utf-8") as fh:
        paths = json.load(fh)
    for i in only:
        if i not in paths:
            ap.error(f"unknown id {i}")
    ids = only or sorted(paths)
    # an image gets the comparison with its "<id>-extracted" sibling when the paths file has one
    wanted = set(ids)
    for i in ids:
        if i + "-extracted" in paths:
            wanted.add(i + "-extracted")
    missing = [f"{i}: {paths[i]}" for i in sorted(wanted) if not os.path.exists(paths[i])]
    if missing:
        print("missing paths, nothing was run:\n  " + "\n  ".join(missing), file=sys.stderr)
        return 1
    t0 = time.time()
    result = {"oracle": {"script": "oracle_real_discs.py", "sector_size": RAW}, "images": {}, "folders": {}}
    failures = 0
    with multiprocessing.Pool(a.workers or None) as pool:
        for image_id in sorted(wanted):
            p = paths[image_id]
            t = time.time()
            if os.path.isdir(p):
                result["folders"][image_id] = oracle_folder(pool, p)
                print(f"{image_id}: folder, {len(result['folders'][image_id]['files'])} files, {time.time() - t:.1f}s",
                      file=sys.stderr, flush=True)
            else:
                e = oracle_image(pool, image_id, p, a.chunk)
                result["images"][image_id] = e
                if e["iso9660"]["error"]:
                    failures += 1
                    print(f"{image_id}: WARNING ISO 9660: {e['iso9660']['error']}", file=sys.stderr)
                print(f"{image_id}: {e['data_track']['sectors']} data-track sectors, {len(e['iso9660']['files'])} files, "
                      f"{time.time() - t:.1f}s", file=sys.stderr, flush=True)
    for image_id, e in result["images"].items():
        sib = result["folders"].get(image_id + "-extracted")
        if sib is not None and e["iso9660"]["error"] is None:
            e["extracted_comparison"] = compare_extracted(e, sib)
    os.makedirs(os.path.dirname(os.path.abspath(a.out)), exist_ok=True)
    with open(a.out, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(result, fh, indent=1, sort_keys=True)
        fh.write("\n")
    print(f"wrote {a.out} in {time.time() - t0:.1f}s", file=sys.stderr)
    return 2 if failures else 0


if __name__ == "__main__":
    multiprocessing.freeze_support()
    sys.exit(main())
