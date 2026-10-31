"""p12.py - E20.h4e2 T0 P12: the arithmetic of the plan: the 32 values C65 reads equal trunc(256 sin(2 pi i / 256)) and sin[(i + 64) & 255] at the 32 multiples of 8, and the lists of the plan."""
import math
sin = [int(256 * math.sin(2 * math.pi * i / 256)) for i in range(256)]
cos = [sin[(i + 64) & 255] for i in range(256)]
PLAN_COS = [256, 251, 236, 212, 181, 142, 97, 49, 0, -49, -97, -142, -181, -212, -236, -251, -256, -251, -236, -212, -181, -142, -97, -49, 0, 49, 97, 142, 181, 212, 236, 251]
c = [cos[8 * i] for i in range(32)]
s = [sin[8 * i] for i in range(32)]
print('cos at 8*idx equals the plan list:', c == PLAN_COS)
print('sin at 8*idx equals the plan list shifted by 8 (sin[idx] = cos[(idx - 8) & 31]):', s == [PLAN_COS[(i - 8) & 31] for i in range(32)])
print('push X max', max(abs(v * 3 << 8) for v in c), 'push Y max', max(abs(v << 9) for v in s))
print('east d=24 idx=12:', (c[12] * 3 << 8, s[12] << 9), 'south d=0 idx=20:', (c[20] * 3 << 8, s[20] << 9), 'west d=8 idx=28:', (c[28] * 3 << 8, s[28] << 9), 'north d=16 idx=4:', (c[4] * 3 << 8, s[4] << 9))
