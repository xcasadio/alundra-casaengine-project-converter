import mdis as m, struct, math
def s16(a): return struct.unpack_from('<h', m.D, m.off(a))[0]
SIN = [s16(0x800204F0 + 2*i) for i in range(256)]
COS = [s16(0x800206F0 + 2*i) for i in range(256)]
print("sin == trunc(256 sin)?", all(SIN[i] == int(256*math.sin(2*math.pi*i/256)) for i in range(256)))
print("cos == trunc(256 cos)?", all(COS[i] == int(256*math.cos(2*math.pi*i/256)) for i in range(256)))
print("cos[i]==sin[(i+64)&255]", all(COS[i]==SIN[(i+64)&255] for i in range(256)))
print("sin[0], sin[64], cos[0]", SIN[0], SIN[64], COS[0])
print("cos at 8*idx", [COS[8*i] for i in range(32)])
print("sin at 8*idx", [SIN[8*i] for i in range(32)])
# what follows the tables?
print("next after 0x800206F0+512: ", [s16(0x800206F0+512+2*i) for i in range(4)])
# check differences between float round and trunc for entries
bad=[i for i in range(256) if SIN[i]!=round(256*math.sin(2*math.pi*i/256))]
print("entries where round != table:", len(bad))
