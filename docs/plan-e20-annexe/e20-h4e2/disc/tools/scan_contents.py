"""scan_contents.py - read-only corpus scan: the Contents byte of every placed entity / sprite record of the 483 maps, and of the global page (map_alundra.json): any value that would make an item-drop spawn (page 0, index Contents + 0x1E) the global sprite 154 (Contents 124) or the tornado 24 (Contents -6: impossible)."""
import json,glob,re,collections
D=r"D:/development/repo/alundra-casaengine-project-converter/data-extracted/data"
cnt=collections.Counter(); hits=[]
for f in glob.glob(D+"/map_*.json"):
    mm=re.search(r'map_(\d+)\.json$',f)
    if not mm: continue
    mid=int(mm.group(1))
    d=json.load(open(f,encoding='utf-8-sig'))
    si=d['SpriteInfo']
    for e in ((si['Entities'] or {}).get('Entities') or []):
        if not e: continue
        c=e.get('Contents',0); cnt[c]+=1
        if c==124: hits.append((mid,'entity',e['SpriteTableIndex']))
    for r in (si['SpriteRecords'] or []):
        if r and r['Header']['Contents']==124: hits.append((mid,'record',r['Header']['Sector5Id']))
print('entity Contents histogram (top):',cnt.most_common(12)); print('max',max(cnt)); print('Contents==124:',hits)
d=json.load(open(D+"/map_alundra.json",encoding='utf-8-sig'))
g=[(x['Header']['Sector5Id'],x['Header']['Contents']) for x in d['SpriteInfo']['SpriteRecords'] if x and x['Header']['Contents']]
print('global page records with Contents != 0:',g)
