import sys
sys.path.insert(0, 'run')
import lib
hits = []
for ins in lib.all_ins():
    if ins.mnemonic in ('addiu', 'ori', 'slti', 'sltiu', 'andi', 'xori') and ins.op_str.endswith(', 0x199'):
        hits.append((ins.address, ins.mnemonic, ins.op_str))
print('immediate 0x199:', [(hex(a), m, o) for a, m, o in hits])
# references to the seeds' type 1 are too common; look for the call sites of the two starts and the two pot handlers instead
targets = {0x80034224: 'start_beans', 0x80035204: 'drv_beans', 0x80034ACC: 'cancel_beans', 0x8007BB30: 'C73', 0x8007F7CC: 'E21', 0x800619DC: 'A20', 0x8007BB9C: 'C74'}
jal = {}
for ins in lib.all_ins():
    if ins.mnemonic in ('jal', 'j'):
        try:
            t = int(ins.op_str, 16)
        except ValueError:
            continue
        if t in targets:
            jal.setdefault(targets[t], []).append(hex(ins.address))
print('direct calls/jumps:', jal)
# the data words (dispatch tables) that hold the handler addresses
import struct
words = {}
for a in range(0x80020000, 0x80020000 + len(lib.DATA) - lib.OFF - 4, 4):
    v = lib.u32(a)
    if v in targets:
        words.setdefault(targets[v], []).append(hex(a))
print('table words:', words)
