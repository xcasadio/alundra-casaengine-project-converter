"""Cross-check of a cooked 2048 image against its raw 2352 twin (Python standard library only).

Usage: python -I crosscheck_cooked.py <raw image> <cooked image>

Checks that both images have the same number of sectors and that, sector by sector, the cooked bytes equal bytes
24..2071 of the matching raw sector (Mode 2 user data window). Exit code 0 on equality, 1 otherwise.
"""
import os
import sys

RAW = 2352
COOKED = 2048
DATA_OFFSET = 24


def main(raw_path, cooked_path):
    raw_size = os.path.getsize(raw_path)
    cooked_size = os.path.getsize(cooked_path)
    problems = []
    if raw_size % RAW:
        problems.append(f"raw size {raw_size} is not a multiple of {RAW}")
    if cooked_size % COOKED:
        problems.append(f"cooked size {cooked_size} is not a multiple of {COOKED}")
    raw_sectors = raw_size // RAW
    cooked_sectors = cooked_size // COOKED
    print(f"raw:    {raw_path}\n        {raw_size} bytes, {raw_sectors} sectors")
    print(f"cooked: {cooked_path}\n        {cooked_size} bytes, {cooked_sectors} sectors")
    if raw_sectors != cooked_sectors:
        problems.append(f"sector count differs: raw {raw_sectors}, cooked {cooked_sectors}")

    mismatched = []
    with open(raw_path, "rb") as raw, open(cooked_path, "rb") as cooked:
        for lba in range(min(raw_sectors, cooked_sectors)):
            raw_sector = raw.read(RAW)
            cooked_sector = cooked.read(COOKED)
            if raw_sector[DATA_OFFSET:DATA_OFFSET + COOKED] != cooked_sector:
                mismatched.append(lba)

    if mismatched:
        problems.append(f"{len(mismatched)} sectors differ, first LBAs: {mismatched[:10]}")

    if problems:
        print("MISMATCH")
        for problem in problems:
            print("  -", problem)
        return 1

    print(f"OK: all {cooked_sectors} cooked sectors equal bytes 24..2071 of the matching raw sector")
    return 0


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(__doc__)
        sys.exit(2)
    sys.exit(main(sys.argv[1], sys.argv[2]))
