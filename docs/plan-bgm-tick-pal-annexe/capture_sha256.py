"""T3.1 of docs/plan-bgm-tick-pal.md, plan P9: the one capture made after the data. Writes oracle_sha256_pal.tsv from a
PAL music render: one row per written track (SoundIndex, File, Frames, SHA256 of the WAV), sorted by SoundIndex, then one
row for bgm.json itself (SoundIndex empty, File "bgm.json", Frames empty, SHA256 of the file). LF line ends.
Usage: python -I capture_sha256.py <extraction dir containing sound/> <output tsv>
"""
import hashlib
import json
import os
import sys


def sha256(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for chunk in iter(lambda: f.read(1 << 20), b''):
            h.update(chunk)
    return h.hexdigest()


def main():
    sound = os.path.join(sys.argv[1], 'sound')
    bgm_json = os.path.join(sound, 'bgm.json')
    entries = sorted(json.load(open(bgm_json, encoding='utf-8')), key=lambda e: e['SoundIndex'])
    lines = ['SoundIndex\tFile\tFrames\tSHA256']
    for e in entries:
        lines.append('%d\t%s\t%d\t%s' % (e['SoundIndex'], e['File'], e['Frames'], sha256(os.path.join(sound, 'bgm', e['File']))))
    lines.append('\tbgm.json\t\t%s' % sha256(bgm_json))
    with open(sys.argv[2], 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(lines) + '\n')
    print('%d tracks + bgm.json -> %s' % (len(entries), sys.argv[2]))


if __name__ == '__main__':
    main()
