from m10run import *
R = Run(156, 440, 'right', flags=(215, 712), events=True)
m = R.m
vals = set(); vals2 = set(); first = None
for t in range(1, 400):
    row = R.step(pad_hold(t, 'right'))
    a = m.peek(0x800DC4B8); b = m.peek(0x80152F08)
    vals.add(a); vals2.add(b)
print('word 0x800DC4B8 values over 399 ticks:', sorted(hex(v) for v in vals), '; menu word 0x80152F08 values:', sorted(hex(v) for v in vals2), '; bits 0x48 test used by 0x8003B388 -> only pass 0x800384F4 would run if set')
