"""Seed spellworld.make by R-EL-1, right before its uninit reads are cleared: the slot index at +0 and -1 at +0x48, and the blank template's +0x48."""
import sys

p = sys.argv[1]
t = open(p, encoding="utf-8", newline="").read()
nl = "\r\n" if "\r\n" in t else "\n"
old = "    m.uninit_reads.clear()" + nl + "    return m, STATS, placed" + nl
assert t.count(old) == 1, p
new = ("    m.poke(0x80134368 + 0x48, 0xFFFFFFFF)" + nl + "    for i in range(1, 64):" + nl + "        m.poke(ent(i), i)" + nl + "        m.poke(ent(i) + 0x48, 0xFFFFFFFF)" + nl + old)
open(p, "w", encoding="utf-8", newline="").write(t.replace(old, new))
print("seeded", p)
