import sys, json
sys.path.insert(0, 'D:/development/repo/alundra-casaengine-project-converter/alundra-project/../')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
mp = m.Map(12)
print(mp.d['name'], len(mp.records))
for i, r in enumerate(mp.records[:6]):
    print(i, json.dumps(r, ensure_ascii=False)[:600])
