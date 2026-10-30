"""Critic copy only: byte-exact rename of the property "C" -> "DustEffectId" in the archived TiledMapExporter.cs (nothing else)."""
import sys

path = sys.argv[1]
data = open(path, "rb").read()
old = b'TiledProperty.Int("C", gameMap.Info.C)'
new = b'TiledProperty.Int("DustEffectId", gameMap.Info.C)'
n = data.count(old)
if n != 1:
    print("EXPECTED exactly one occurrence, found", n)
    sys.exit(1)
open(path, "wb").write(data.replace(old, new))
print("renamed 1 occurrence; bytes", len(data), "->", len(data) + len(new) - len(old))
