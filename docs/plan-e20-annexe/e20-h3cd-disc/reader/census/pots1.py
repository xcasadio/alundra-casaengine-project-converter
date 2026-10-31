"""Census of the magic pot (sprite page 153, type 0x199) and of the bean pickups across the exported maps. Read-only."""
import sys, json, glob, os, re, collections
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
ids = []
for f in glob.glob(m.MAPS + "/*/*/events/*.events.json"):
    base = os.path.basename(os.path.dirname(os.path.dirname(f.replace("\\", "/"))))
    mm = re.search(r"-(\d+)$", base)
    if mm: ids.append(int(mm.group(1)))
ids = sorted(set(ids))
print("maps", len(ids))
pots = []
beans = []
for mid in ids:
    try: mp = m.Map(mid)
    except Exception as e:
        print("skip", mid, e); continue
    for r in mp.records:
        nm = r.get("EntityName", "")
        if "Pot magique" in nm:
            pots.append((mid, mp.d["name"], int(r["Index"]), int(r["XPos"]), int(r["YPos"]), int(r["Height"]), r["SpriteDirection"], r["EventCodesC_TickIndex"], r["EventCodesA_LoadIndex"], r["EventCodesB_MapIndex"]))
        if "Haricots" in nm or "Graine" in nm:
            beans.append((mid, mp.d["name"], int(r["Index"]), nm, int(r["XPos"]), int(r["YPos"]), int(r["Height"])))
print("pots", len(pots), "maps", sorted(set(p[0] for p in pots)))
for p in pots: print("pot", p)
print("beans placed", len(beans))
for b in beans: print("beans", b)
