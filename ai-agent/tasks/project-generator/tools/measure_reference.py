"""measure_reference.py - the measurements of T0.3 over the reference extraction and project of T0.2. Read-only.

usage: python -I measure_reference.py <data-extracted-dir> <project-dir> <analyser-tools-dir>
Prints one section per measurement. From ai-agent/tasks/project-generator-tasks.md, task T0.3.
"""
import glob
import json
import os
import re
import sys

sys.stdout.reconfigure(encoding="utf-8")
extracted, project, tools = sys.argv[1:4]


def load(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


print("## Native map files")
maps = sorted(glob.glob(os.path.join(extracted, "data", "map_*.json")))
indices = sorted(int(m) for m in (re.fullmatch(r"map_(\d+)\.json", os.path.basename(p)) for p in maps) if m for m in [m.group(1)])
print(f"map_N.json files: {len(indices)}, min {indices[0]}, max {indices[-1]}, contiguous {indices == list(range(indices[0], indices[-1] + 1))}")
print("map_alundra.json present:", os.path.exists(os.path.join(extracted, "data", "map_alundra.json")))

print("\n## Cell Height and Flags in the Tiled companions")
max_height, max_flags, cells = 0, 0, 0
for path in glob.glob(os.path.join(extracted, "data", "tiled", "map_*.alundra.json")):
    for cell in load(path).get("Cells", []):
        cells += 1
        max_height = max(max_height, cell.get("Height", 0))
        max_flags = max(max_flags, cell.get("Flags", 0))
print(f"cells {cells}, max Height {max_height}, max Flags {max_flags}, Flags above int32 max: {max_flags > 2**31 - 1}")

print("\n## Frames arrays longer than NumberOfFrames (all native map JSON)")
longer, checked = 0, 0


def walk(node):
    global longer, checked
    if isinstance(node, dict):
        if isinstance(node.get("Frames"), list) and isinstance(node.get("NumberOfFrames"), int):
            checked += 1
            if len(node["Frames"]) > node["NumberOfFrames"]:
                longer += 1
        for value in node.values():
            walk(value)
    elif isinstance(node, list):
        for value in node:
            walk(value)


for path in maps + [os.path.join(extracted, "data", "map_alundra.json")]:
    walk(load(path))
print(f"objects with Frames and NumberOfFrames: {checked}, with more Frames than NumberOfFrames: {longer}")

print("\n## Tiled tileset layout (Compact = 16 columns)")
columns = {}
for path in glob.glob(os.path.join(extracted, "data", "tiled", "map_*_tileset.tsj")):
    c = load(path).get("columns")
    columns[c] = columns.get(c, 0) + 1
print("columns histogram:", columns)

print("\n## Repository CSV row counts")
for name in ("MapMusicIndex.csv", "MapSoundGroupIndex.csv", "EntityNames.csv", "EtcIndexTable.csv"):
    path = os.path.join(tools, name)
    with open(path, encoding="utf-8-sig") as f:
        lines = [l for l in f.read().splitlines() if l.strip()]
    print(f"{name}: {len(lines)} non-empty lines")

print("\n## Audio manifests")
bgm = load(os.path.join(extracted, "sound", "bgm.json"))
print(f"bgm.json entries {len(bgm)}, with TickRate {sum(1 for e in bgm if 'TickRate' in e)}, "
      f"TickRate values {sorted({e.get('TickRate') for e in bgm if 'TickRate' in e})}")
wavs = sorted(os.listdir(os.path.join(extracted, "sound", "bgm")))
print(f"bgm WAV files {len(wavs)}; every bgm.json File exists: "
      f"{all(os.path.exists(os.path.join(extracted, 'sound', 'bgm', os.path.basename(e['File']))) for e in bgm)}")
sfx = load(os.path.join(extracted, "sound", "sfx.json"))
print(f"sfx.json entries {len(sfx)}, with a non-null SkipReason {sum(1 for e in sfx if e.get('SkipReason'))}")
with open(os.path.join(extracted, "sound", "bgm", wavs[0]), "rb") as f:
    h = f.read(44)
print(f"{wavs[0]} header: RIFF={h[0:4]!r} WAVE={h[8:12]!r} channels={int.from_bytes(h[22:24], 'little')} "
      f"rate={int.from_bytes(h[24:28], 'little')} bits={int.from_bytes(h[34:36], 'little')}")

print("\n## Wind tiles")
wind = load(os.path.join(extracted, "ui", "wind.json"))
pairs = [(e["U0"], e["V0"]) for e in wind]
print(f"wind.json entries {len(wind)}, distinct (U0,V0) {len(set(pairs))}, sorted by (U0,V0): {pairs == sorted(pairs)}")

print("\n## ETC string table")
etc = load(os.path.join(extracted, "data", "ETC_RES.R.json"))
keys = list(etc.keys())
print(f"keys {len(keys)}, null values {sum(1 for v in etc.values() if v is None)}, "
      f"order is ordinal string order: {keys == sorted(keys)}, numeric order: {keys == sorted(keys, key=int)}")

print("\n## hero_effects.json: raw nested-subtree text")
# newline="" keeps CRLF as it is on disk (text mode would turn it into LF and hide the real line ends).
hero = open(os.path.join(project, "Sprites", "hero", "hero_effects.json"), encoding="utf-8", newline="").read()
records = load(os.path.join(extracted, "data", "map_alundra.json"))["SpriteInfo"]["SpriteEffectRecords"]
plain = json.dumps(records, indent=2)
lines = plain.split("\n")
reindented = "\n".join([lines[0]] + ["    " + l for l in lines[1:]])
print(f"records {len(records)}; hero_effects.json {len(hero)} chars; first line {hero.splitlines()[0]!r}, "
      f"second line indent {len(hero.splitlines()[1]) - len(hero.splitlines()[1].lstrip())}")
print("equal to the records serialized with 2-space indent and every line after the first prefixed by 4 spaces:",
      reindented == hero.replace("\r\n", "\n"))
print("line endings in hero_effects.json:", "CRLF" if "\r\n" in hero else "LF")
