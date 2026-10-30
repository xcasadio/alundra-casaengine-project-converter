"""Byte-exact edit of AlundraTools/docs/datas-bin-structure.md (ISO-8859-1) for the dry run (applied to the COPY only).

usage: python -I edit_doc.py <copy-of-the-doc> <head-blob-of-the-doc> [replace|append]   (default replace)

The git blob has LF line ends; the archive copy written by git archive on this machine has CRLF line ends (core.autocrlf=true), the edit works on both. The only change: the
description of the row of the byte 10 ('C'), exactly one line, everything else byte for byte identical (the 5 lines
that carry the byte 0xD7 stay as they are).
"""
import hashlib
import sys

path, head_path = sys.argv[1:3]
mode = sys.argv[3] if len(sys.argv) > 3 else "replace"
old_row = b"| 10 | `byte` | `C` | Unknown / reserved |"
new_row = {
    "replace": b"| 10 | `byte` | `C` | Dust effect id (exported as the Tiled map property `DustEffectId`) |",
    "append": b"| 10 | `byte` | `C` | Unknown / reserved (exported as the Tiled map property `DustEffectId`) |",
}[mode]

data = open(path, "rb").read()
head = open(head_path, "rb").read()
if data != head:
    print("copy differs from the HEAD blob before the edit (line ends?):", len(data), len(head))
if data.count(old_row) != 1:
    print("EXPECTED exactly one old row, found", data.count(old_row))
    sys.exit(1)
new = data.replace(old_row, new_row)
open(path, "wb").write(new)

print("doc bytes before/after:", len(data), len(new), "delta", len(new) - len(data))
print("0xD7 bytes before/after:", data.count(b"\xd7"), new.count(b"\xd7"))
print("lines before/after:", data.count(b"\n"), new.count(b"\n"))
a = data.split(b"\n")
b = new.split(b"\n")
changed = [i + 1 for i in range(len(a)) if a[i] != b[i]]
print("changed line numbers:", changed)
print("sha1 before", hashlib.sha1(data).hexdigest(), "after", hashlib.sha1(new).hexdigest())
