import sys, time
sys.path.insert(0,'.')
import water1_lib as L
DECOY=(1100,900)
t0=time.time()
import water1_lib
def hook(m,t):
    if t%20==0:
        print('tick',t,'elapsed',round(time.time()-t0,1),flush=True)
res = L.run(ticks=140, herohp=(4,12), targets=[DECOY]*61, hook=hook)
print('done', time.time()-t0)
