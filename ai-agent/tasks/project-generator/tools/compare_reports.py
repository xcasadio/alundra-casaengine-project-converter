"""compare_reports.py - compare two converter/generator report.json files after the normalization of plan P2.

usage: python -I compare_reports.py <report-a> <report-b> <out-root-a> <in-root-a> <out-root-b> <in-root-b> [mask ...]

Step 1: in every string of Messages, Warnings, WarningsByCategory and Errors, the run's absolute output root becomes
<OUT> and its input root becomes <IN> (the roots are given as passed on the command line; both '/' and '\\' spellings
are replaced).
Step 2: only the named JSON elements are masked. A mask is a dotted path; a final '*' masks every VALUE of that object
(its keys are still compared). Masking a whole list or object is refused.
Default mask: Metrics.TotalDurationSeconds and Metrics.PhaseDurationsSeconds.* (ConversionReport.cs:23-25, 134-136).
Prints every difference and exits 1 when there is one, 0 otherwise.
From ai-agent/tasks/project-generator-tasks.md, task T0.2.
"""
import json
import sys

STRING_SECTIONS = ("Messages", "Warnings", "WarningsByCategory", "Errors")
DEFAULT_MASK = ["Metrics.TotalDurationSeconds", "Metrics.PhaseDurationsSeconds.*"]
MASKED = "<MASKED>"


def spellings(root):
    forms = {root, root.replace("\\", "/"), root.replace("/", "\\")}
    return sorted((f for f in forms if f), key=len, reverse=True)


def replace_roots(value, out_root, in_root):
    if isinstance(value, str):
        for form in spellings(out_root):
            value = value.replace(form, "<OUT>")
        for form in spellings(in_root):
            value = value.replace(form, "<IN>")
        return value
    if isinstance(value, list):
        return [replace_roots(v, out_root, in_root) for v in value]
    if isinstance(value, dict):
        return {k: replace_roots(v, out_root, in_root) for k, v in value.items()}
    return value


def apply_mask(report, mask):
    parts = mask.split(".")
    node = report
    for part in parts[:-1]:
        if not isinstance(node, dict) or part not in node:
            return
        node = node[part]
    last = parts[-1]
    if last == "*":
        if not isinstance(node, dict):
            raise SystemExit(f"mask {mask}: '*' needs an object")
        for key in node:
            if isinstance(node[key], (dict, list)):
                raise SystemExit(f"mask {mask}: refusing to mask a whole list or object ({key})")
            node[key] = MASKED
    elif isinstance(node, dict) and last in node:
        if isinstance(node[last], (dict, list)):
            raise SystemExit(f"mask {mask}: refusing to mask a whole list or object")
        node[last] = MASKED


def normalize(report, out_root, in_root, masks):
    report = dict(report)
    for section in STRING_SECTIONS:
        if section in report:
            report[section] = replace_roots(report[section], out_root, in_root)
    for mask in masks:
        apply_mask(report, mask)
    return report


def diff(a, b, path, out):
    if type(a) is not type(b):
        out.append(f"{path}: {a!r} != {b!r}")
    elif isinstance(a, dict):
        for key in sorted(set(a) | set(b)):
            if key not in a:
                out.append(f"{path}.{key}: missing in A")
            elif key not in b:
                out.append(f"{path}.{key}: missing in B")
            else:
                diff(a[key], b[key], f"{path}.{key}", out)
    elif isinstance(a, list):
        if len(a) != len(b):
            out.append(f"{path}: {len(a)} items != {len(b)} items")
        for i, (x, y) in enumerate(zip(a, b)):
            diff(x, y, f"{path}[{i}]", out)
    elif a != b:
        out.append(f"{path}: {a!r} != {b!r}")


def main():
    if len(sys.argv) < 7:
        raise SystemExit(__doc__)
    report_a, report_b, out_a, in_a, out_b, in_b = sys.argv[1:7]
    masks = sys.argv[7:] or DEFAULT_MASK
    a = normalize(json.load(open(report_a, encoding="utf-8")), out_a, in_a, masks)
    b = normalize(json.load(open(report_b, encoding="utf-8")), out_b, in_b, masks)
    differences = []
    diff(a, b, "$", differences)
    for line in differences:
        print(line.encode("ascii", "backslashreplace").decode("ascii"))
    print(f"masks: {masks}")
    print("VERDICT: " + ("equal after normalization" if not differences else f"{len(differences)} difference(s)"))
    sys.exit(1 if differences else 0)


main()
