"""Seed the bench by R-EL-1 in build(), right after G.make: the slot index at +0 and -1 at +0x48, and the blank template's +0x48, as the map load 0x8003B24C writes them."""
import sys

p = sys.argv[1]
t = open(p, encoding="utf-8", newline="").read()
old = "    m, STATS = G.make(item, hero_px=(hx, hy), cells=md.cells, hero_dir=G.DIRS[hdir], indices=indices, weapon=weapon, extra_items=extra_items)\n"
if old not in t:
    old = old.replace("\n", "\r\n")
assert t.count(old) == 1
nl = "\r\n" if old.endswith("\r\n") else "\n"
new = old + "    m.poke(0x80134368 + 0x48, 0xFFFFFFFF)" + nl + "    for i in range(1, 64):" + nl + "        m.poke(W.ent(i), i)" + nl + "        m.poke(W.ent(i) + 0x48, 0xFFFFFFFF)" + nl
open(p, "w", encoding="utf-8", newline="").write(t.replace(old, new))
print("seeded")
