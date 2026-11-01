import sys
sys.path.insert(0,'tools')
import classify as C, pairs as PR
want=sys.argv[1:]
for fam,f,o,n in PR.pairs():
    if f not in want: continue
    a,b=PR.rd(o),PR.rd(n)
    r=C.classify(a,b,f)
    print('##',fam,f,'N',r['N'],'M',r['M'],'A',r['A'])
    for u in r['unc'][:8]: print(' UNC line',u[0],u[3],'\n   O:',u[1],'\n   N:',u[2])
    for tag,oo,nn in r['blocks'][:4]:
        print(' BLOCK',tag); [print('   O:',x[:200]) for x in oo[:6]]; [print('   N:',x[:200]) for x in nn[:6]]
