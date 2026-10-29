import json, sys
K = r"C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2-critic/keys_r1/"
def load(n): return json.load(open(K + n + '.json'))
if __name__ == '__main__':
    k = load(sys.argv[1])
    rows = k['rows']
    print(k['meta'])
    print("row keys", list(rows[0].keys()))
    r = rows[40]
    print({kk: r[kk] for kk in r if kk not in ('ents',)})
    print(r['ents'].keys())
    for i, e in r['ents'].items(): print(i, e)
