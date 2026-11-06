"""T2.2 of docs/plan-bgm-tick-pal.md: generate the C# tables of BgmPalOracle.cs (converter tests) from oracle-pal.tsv,
so the expected values of the real-data music tests are the predicted oracle, copied without hand transcription.
Prints the three table bodies; the test file is written by hand around them.
Usage: python -I gen_test_tables.py
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))
rows = []
with open(os.path.join(HERE, '..', 'oracle-pal.tsv'), encoding='utf-8') as f:
    header = f.readline().rstrip('\n').split('\t')
    for line in f:
        rows.append(dict(zip(header, line.rstrip('\n').split('\t'))))


def emit(title, items, per_line):
    print('    // ' + title)
    for i in range(0, len(items), per_line):
        print('        ' + ' '.join(items[i:i + per_line]))
    print()


loops = ['(%s, %s, %s, %s),' % (r['SoundIndex'], r['LoopStartFrame'], r['Frames'], r['LoopStartSample'])
         for r in rows if r['Kind'] == 'loop']
oneshots = ['(%s, %s),' % (r['SoundIndex'], r['MinFramesOneShot'])
            for r in rows if r['Kind'] == 'oneshot' and r['SoundIndex'] != '44']
notes = ['(%s, %s, %s),' % (r['SoundIndex'], r['FirstNote_50'], r['FirstNoteSample'])
         for r in rows if 1 <= int(r['SoundIndex']) <= 43]
emit('LoopingTracks: (SoundIndex, LoopStartFrame = J1, Frames = J2, LoopStartSample = start(J1)), %d rows' % len(loops), loops, 3)
emit('OneShotTracks: (SoundIndex, MinFrames = end tick + 1), %d rows' % len(oneshots), oneshots, 4)
emit('FirstNotes: (SoundIndex, FirstNoteTick, FirstNoteSample = start(FirstNoteTick)), %d rows' % len(notes), notes, 4)
