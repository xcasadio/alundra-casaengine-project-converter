import math
from myexe import *
sin=[s16(0x800204F0+2*k) for k in range(256)]
cos=[s16(0x800206F0+2*k) for k in range(256)]
tr=[int(256*math.sin(2*math.pi*k/256)) for k in range(256)]
print('sin==trunc', sin==tr, 'cos[k]==sin[k+64]', all(cos[k]==sin[(k+64)%256] for k in range(256)))
rd=[round(256*math.sin(2*math.pi*k/256)) for k in range(256)]
print('round mismatches', sum(1 for a,b in zip(sin,rd) if a!=b))
print(sin[:8],sin[60:70],cos[:4])
# direction tables 32 entries
tx=[s16(0x80023654+2*k) for k in range(32)]
ty=[s16(0x80023694+2*k) for k in range(32)]
print(tx);print(ty)
