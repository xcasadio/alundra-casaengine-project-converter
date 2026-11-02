import re,sys
for f in sys.argv[1:]:
    rows=open(f).read().split('\n')
    land=sup=wake=None
    for l in rows:
        if not l.startswith('f'): continue
        n=int(l[1:4])
        m=re.search(r'bean\(status=(\d+) z=([\d.-]+) gnd=(\d) riding=(\w+)',l)
        ta=int(re.search(r'pot\(ta=(\d+)',l).group(1))
        if m and m.group(4)=='POTLOGIC' and sup is None: sup=n
        if m and m.group(3)=='1' and land is None and n>8: land=n
        if ta==1 and wake is None: wake=n
    potz=set(re.search(r'pot\(ta=\d+ z=([\d.-]+)',l).group(1) for l in rows if l.startswith('f') and int(re.search(r'pot\(ta=(\d+)',l).group(1))==0)
    print(f,'L(bean gnd=1)',land,'support POTLOGIC',sup,'wake',wake,'potz asleep',potz)
