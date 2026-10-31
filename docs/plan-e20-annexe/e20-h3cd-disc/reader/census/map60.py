import sys, json
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
mp = m.Map(60)
print(mp.d['name'], 'C table', mp.T['C'][:16] if isinstance(mp.T['C'], list) else type(mp.T['C']))
print('codes keys', type(mp.C), len(mp.C))
