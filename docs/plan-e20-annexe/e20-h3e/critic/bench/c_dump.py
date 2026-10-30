import sys, json
from my_maps import SIZES, DATA, programs, decode
mid=int(sys.argv[1]); lo=int(sys.argv[2]); hi=int(sys.argv[3])
d=json.load(open(DATA+'map_%d.json'%mid,encoding='utf-8-sig'))
codes,tabs,offs=programs(d)
print('len',len(codes),'tabs',{k:v for k,v in tabs.items()})
for (p,op,raw,name) in decode(codes,lo,hi):
    print('%5d %02x %-40s %s'%(p,op,name,list(raw) if raw else ''))
