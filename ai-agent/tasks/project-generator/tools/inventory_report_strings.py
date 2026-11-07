"""inventory_report_strings.py - list the strings of a report.json that hold a path or a file name.

usage: python -I inventory_report_strings.py <report.json>
A string is listed when it contains a drive root (X:/ or X:\\), a '/' or '\\' separator, or one of the extensions
.json .png .wav .tmj .tsj .csv .world, or the word data-extracted. From ai-agent/tasks/project-generator-tasks.md, T0.2.
"""
import json
import re
import sys

PATTERN = re.compile(r"[A-Za-z]:[/\\]|[/\\]|\.(json|png|wav|tmj|tsj|csv|world)\b|data-extracted")


def walk(node, path=""):
    if isinstance(node, dict):
        for key, value in node.items():
            yield from walk(value, f"{path}.{key}")
    elif isinstance(node, list):
        for index, value in enumerate(node):
            yield from walk(value, f"{path}[{index}]")
    elif isinstance(node, str):
        yield path, node


report = json.load(open(sys.argv[1], encoding="utf-8"))
strings = list(walk(report))
hits = [(p, s) for p, s in strings if PATTERN.search(s)]
print(f"strings {len(strings)}, with a path or a file name {len(hits)}")
for path, text in hits:
    print(f"  {path} = {text[:200]}".encode("ascii", "backslashreplace").decode("ascii"))
