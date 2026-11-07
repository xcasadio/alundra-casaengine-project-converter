"""converter_reads.py - list, per converter source file, the JSON property names it reads and the data-extracted
paths it names (string literals only). Read-only; output is a Markdown table on stdout.

usage: python -I converter_reads.py <converter-source-dir>
Property reads recognised: GetProperty("x"), TryGetProperty("x", ...), ["x"] indexers, Value<T>("x").
Intermediate names recognised in string literals: data/ui/sound/memorycard/closing/tiled folders and the file names of
data-extracted. From ai-agent/tasks/project-generator-tasks.md, task T0.3.
"""
import os
import re
import sys

PROPERTY = re.compile(r'(?:GetProperty|TryGetProperty|Value<[^>]+>)\(\s*"([^"]+)"|\[\s*"([^"]+)"\s*\]')
LITERAL = re.compile(r'"((?:[^"\\]|\\.)*)"')
INTERMEDIATE = re.compile(
    r'^(data|ui|sound|memorycard|closing|tiled|bgm|sfx)$'
    r'|map_alundra|map_\{|_spritesheet|_effectsheet|_tilesheet|_tileset|\.alundra\.json'
    r'|bgm\.json|sfx\.json|BALANCE\.BIN\.json|ETC_RES\.R\.json|font3\.(json|png)|wind\.(json|png)'
    r'|loading_screen|memorycardframe|closing_|\.tmj|\.tsj')


def strip_comments(text):
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return "\n".join(line.split("//")[0] if '"' not in line.split("//")[0][-1:] else line for line in text.splitlines())


def main(root):
    rows = []
    for folder, _, files in os.walk(root):
        if any(part in ("bin", "obj") for part in folder.replace("\\", "/").split("/")):
            continue
        for name in sorted(files):
            if not name.endswith(".cs"):
                continue
            path = os.path.join(folder, name)
            code = strip_comments(open(path, encoding="utf-8-sig").read())
            props = sorted({a or b for a, b in PROPERTY.findall(code)})
            names = sorted({lit for lit in LITERAL.findall(code) if INTERMEDIATE.search(lit)})
            if props or names:
                rel = os.path.relpath(path, root).replace("\\", "/")
                rows.append((rel, props, names))
    sys.stdout.reconfigure(encoding="utf-8")
    print("| Converter file | JSON property names used (GetProperty/TryGetProperty/Value reads, and [\"x\"] indexers, "
          "which also cover writes) | data-extracted names in string literals |")
    print("|---|---|---|")
    for rel, props, names in sorted(rows):
        print(f"| `{rel}` | {', '.join(props) or '—'} | {', '.join('`' + n + '`' for n in names) or '—'} |")


main(sys.argv[1])
