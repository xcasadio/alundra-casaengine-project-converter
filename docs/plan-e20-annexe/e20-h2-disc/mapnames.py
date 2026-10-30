import os, re, json
root = r"D:/development/repo/alundra-casaengine-project-converter/alundra-project/Maps"
names = {}
for g in os.listdir(root):
    gp = os.path.join(root, g)
    if not os.path.isdir(gp): continue
    for n in os.listdir(gp):
        m = re.search(r'-(\d+)$', n)
        if m and os.path.isdir(os.path.join(gp, n)):
            names[int(m.group(1))] = g + "/" + n
json.dump(names, open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'mapnames.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
print(len(names))
c = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'gp_census.json')))
for k in c:
    print(k, names.get(int(k)), c[k]['gp'])
