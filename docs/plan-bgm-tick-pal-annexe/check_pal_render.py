"""Check a PAL music render (sound/bgm/*.wav and sound/bgm.json) against oracle-pal.tsv (docs/plan-bgm-tick-pal.md,
T1.2 and T3.1). Read-only. Prints one line per failed check and a summary; exit code 0 when everything holds.

For each looping track: Frames = J2_50, LoopStartFrame = J1_50, LoopStartSample = start(J1_50), WAV size = WavBytes,
the last sample equals the sample just before start(J1) (the end crossfade), FirstAudibleFrame >= FirstNote_50 and the
samples before start(FirstNote_50) are all zero.
For each written one-shot track: no loop fields, Frames >= End_50 + 1, WAV size = 44 + 4 * start(Frames), first note
as above. Every entry carries TickRate 49.761; track 44 is neither written nor listed.

Usage: python -I check_pal_render.py <extraction dir containing sound/>
"""
import json
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
NUM, DEN = 49761, 1000


def start(n):
    return n * 44100 * DEN // NUM


def load_oracle():
    rows = {}
    with open(os.path.join(HERE, 'oracle-pal.tsv'), encoding='utf-8') as f:
        header = f.readline().rstrip('\n').split('\t')
        for line in f:
            r = dict(zip(header, line.rstrip('\n').split('\t')))
            rows[int(r['SoundIndex'])] = r
    return rows


def read_wav(path):
    data = open(path, 'rb').read()
    if data[:4] != b'RIFF' or data[8:12] != b'WAVE':
        raise ValueError('not a WAV: ' + path)
    return data


def frame(data, i):
    """Stereo sample i (left, right) of a 44-byte-header 16-bit stereo WAV."""
    return struct.unpack_from('<hh', data, 44 + 4 * i)


def main():
    root = sys.argv[1]
    sound = os.path.join(root, 'sound')
    entries = json.load(open(os.path.join(sound, 'bgm.json'), encoding='utf-8'))
    by_index = {e['SoundIndex']: e for e in entries}
    oracle = load_oracle()
    failures = []
    checked = {'loop': 0, 'oneshot': 0}

    def fail(n, msg):
        failures.append('track %d: %s' % (n, msg))

    if 44 in by_index or os.path.exists(os.path.join(sound, 'bgm', 'bgm_044.wav')):
        fail(44, 'the silent track is written or listed')
    if len(entries) != 45:
        fail(0, '%d entries in bgm.json, 45 expected' % len(entries))

    for n, o in sorted(oracle.items()):
        if n == 44:
            continue
        e = by_index.get(n)
        if e is None:
            fail(n, 'missing from bgm.json')
            continue
        if e.get('TickRate') != 49.761:
            fail(n, 'TickRate %r' % e.get('TickRate'))
        wav = read_wav(os.path.join(sound, 'bgm', e['File']))
        size_expected = 44 + 4 * start(e['Frames'])
        if len(wav) != size_expected:
            fail(n, 'WAV size %d, expected 44 + 4 * start(Frames) = %d' % (len(wav), size_expected))
        first_note = int(o['FirstNote_50'])
        if e['FirstAudibleFrame'] < first_note:
            fail(n, 'FirstAudibleFrame %d before the first note tick %d' % (e['FirstAudibleFrame'], first_note))
        lead = start(first_note)
        if any(v != 0 for i in range(lead) for v in frame(wav, i)):
            fail(n, 'a sample before start(first note) = %d is not zero' % lead)
        if o['Kind'] == 'loop':
            checked['loop'] += 1
            want = {'Frames': int(o['Frames']), 'LoopStartFrame': int(o['LoopStartFrame']),
                    'LoopStartSample': int(o['LoopStartSample']), 'Looping': True}
            for k, v in want.items():
                if e.get(k) != v:
                    fail(n, '%s %r, oracle %r' % (k, e.get(k), v))
            if len(wav) != int(o['WavBytes']):
                fail(n, 'WAV size %d, oracle %s' % (len(wav), o['WavBytes']))
            last = start(e['Frames']) - 1
            before_loop = int(o['LoopStartSample']) - 1
            if frame(wav, last) != frame(wav, before_loop):
                fail(n, 'last sample %r differs from the sample before start(J1) %r' % (frame(wav, last), frame(wav, before_loop)))
        else:
            checked['oneshot'] += 1
            if e.get('Looping') or e.get('LoopStartFrame') is not None or e.get('LoopStartSample') is not None:
                fail(n, 'one-shot track with loop fields %r' % {k: e.get(k) for k in ('Looping', 'LoopStartFrame', 'LoopStartSample')})
            if e['Frames'] < int(o['MinFramesOneShot']):
                fail(n, 'Frames %d below the end tick + 1 = %s' % (e['Frames'], o['MinFramesOneShot']))

    for f in failures:
        print('FAIL', f)
    print('checked %d looping and %d one-shot tracks: %s' % (checked['loop'], checked['oneshot'],
                                                              'ALL HOLD' if not failures else '%d failure(s)' % len(failures)))
    sys.exit(1 if failures else 0)


if __name__ == '__main__':
    main()
