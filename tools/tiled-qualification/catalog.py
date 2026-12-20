import argparse
from collections import Counter
from contextlib import contextmanager
import csv
import json
import msvcrt
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time

from PIL import Image, ImageChops

import qualify as q


DIRECTORIES = ("source", "candidates", "generator", "launcher", "gameplay", "sdk", "ref", "desktop_ref")
EXPECTED_ERRORS = (ValueError, KeyError, IndexError, TypeError, OSError, subprocess.SubprocessError)


def write(path, value):
    pending = path.with_suffix(path.suffix + ".tmp")
    q.write(pending, value)
    pending.replace(path)


@contextmanager
def lock(path):
    with path.open("a+b") as stream:
        stream.seek(0)
        msvcrt.locking(stream.fileno(), msvcrt.LK_NBLCK, 1)
        try:
            yield
        finally:
            stream.seek(0)
            msvcrt.locking(stream.fileno(), msvcrt.LK_UNLCK, 1)


def baseline(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = list(csv.DictReader(stream))
    q.require([int(row["map"]) for row in rows] == list(range(483)), "Expected ordered IDs 0..482")
    q.require(all((row["class"], row["cli_enabled"]) in {
        ("qualified", "True"), ("replacement", "False"), ("fill-only", "False"), ("blocked", "False"),
    } for row in rows), "Unknown or inconsistent baseline classification")
    active = {int(row["map"]) for row in rows if row["cli_enabled"] == "True"}
    q.require(len(active) == 33, "Expected 33 initially qualified maps")
    return rows, active


def digest_files(directory):
    return {str(path.relative_to(directory)): q.sha(path) for path in sorted(directory.rglob("*")) if path.is_file()}


def checkpoint(directory, map_id, config_hash):
    result = q.read(directory / "checkpoint.json")
    q.require(result["id"] == map_id and result["run"] == config_hash and
              result["status"] in ("passed", "failed"), f"Invalid checkpoint: {directory}")
    attempt = directory / result["attempt"]
    q.require(attempt.parent == directory and re.fullmatch(r"attempt-\d+", attempt.name),
              f"Invalid attempt path: {attempt}")
    q.reject_link(attempt)
    q.reject_links(attempt)
    q.require(result["files"] and digest_files(attempt) == result["files"],
              f"Checkpoint digest mismatch: {attempt}")
    if result["status"] == "passed":
        last = attempt / f"variant-{len(result['variants'])}"
        proof = q.read(last / "proof.json")
        q.require(proof["status"] == "passed" and proof["scenario"]["id"] == map_id and
                  proof["scenario"] == q.read(last / "scenario.json") == result["variants"][-1]["scenario"],
                  f"Passed checkpoint and proof disagree: {attempt}")
        q.require_visual(proof)
    return result, attempt


def clone(source, project, evidence):
    result = subprocess.run(["robocopy", str(source), str(project), "/E", "/COPY:D", "/DCOPY:D",
                             "/R:0", "/W:0", "/MT:4", "/XJ", "/NFL", "/NDL", "/NJH", "/NP"],
                            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, check=False, timeout=60)
    (evidence / "copy.log").write_bytes(result.stdout)
    q.require(0 <= result.returncode < 8, f"Reference copy failed: robocopy exit {result.returncode}")


class Selector:
    def __init__(self, source, candidates, worlds, map_id, fill):
        self.id, self.fill = map_id, fill
        self.scene = q.asset_path(source, worlds[str(map_id)])
        self.tilemap = q.single(self.scene.parent.glob(f"tilemap/*-{map_id}.tileMap"), "runtime tileMap")
        png = f"map_{map_id}_tileset.png"
        tmj = self.tilemap.with_suffix(".tmj")
        self.hashes = {key: q.sha(path) for key, path in {
            "scene": self.scene, "tilemap": self.tilemap, "tmj": tmj,
            "tmj_candidate": candidates / f"map_{map_id}.tmj",
            "png": self.tilemap.parent / png, "png_candidate": candidates / png,
            "tsj": candidates / f"map_{map_id}_tileset.tsj",
        }.items()}
        q.require(self.hashes["tmj"] == self.hashes["tmj_candidate"] and
                  self.hashes["png"] == self.hashes["png_candidate"], "Reference and candidate graphic bundles differ")
        baked, tiled = q.read(self.tilemap), q.read(tmj)
        self.width, self.height = tiled["width"], tiled["height"]
        self.layers = [layer for layer in tiled["layers"] if layer["type"] == "tilelayer"]
        props = baked["custom_properties"]
        self.cells = json.loads(props["AlundraCells"])
        self.nav = q.single((layer["tiles"] for layer in baked["layers"] if layer["name"] == "Navigation"),
                            "navigation layer")
        self.protected = set()
        for kind in ("Wall", "Floor"):
            p = json.loads(props[f"Alundra{kind}Placements"])
            self.protected.update(zip(p["plane"], p["x"], p["y"], strict=True))
        self.gfx = tile_images(candidates / png, q.read(candidates / f"map_{map_id}_tileset.tsj"))
        self.cells_by_edit = self.graphic_cells()

    def graphic_cells(self):
        edits = []
        for i in range(self.width * self.height):
            x, y = i % self.width, i // self.width
            occupied = [(n, layer["data"][i]) for n, layer in enumerate(self.layers) if layer["data"][i]]
            if not occupied:
                continue
            top, old = occupied[-1]
            if old not in self.gfx:
                continue
            planes = range(top + 1, len(self.layers)) if self.fill else (top,)
            edits.extend((n, x, y, old) for n in planes if (n, x, y) not in self.protected)
        return edits

    def predict(self):
        if self.id == 41:
            # Reuse the measured camera and choose a plane other than the previous failed Render_1.
            return self.select(camera=(160, -712), spawn=[26, 25, 1], excluded_plane=1)
        return self.select()

    def retry(self, proof):
        scenario = proof["scenario"]
        q.require("frame" in proof and proof.get("changed_pixels") == 0,
                  "Only an absent visual delta permits a variant")
        return self.select(camera=proof["frame"]["Camera"][:2], spawn=scenario.get("spawn"),
                           excluded=(scenario["layer"], scenario["cell"]))

    def select(self, camera=None, spawn=None, excluded=None, excluded_plane=None):
        ranked = []
        for n, x, y, visible in self.cells_by_edit:
            name = self.layers[n]["name"]
            if (name, [x, y]) == excluded or n == excluded_plane:
                continue
            choices = [(spawn, camera)] if camera is not None else self.nearby_spawns(x, y)
            for start, (cx, cy) in choices:
                px, py = x * 24 - cx + 160, y * 16 + cy + 120
                if not (16 <= px <= 280 and 16 <= py <= 208):
                    continue
                score = abs(px - 76) + abs(py - 100) + abs(x - 24) + abs(y - 25) + n * 6
                ranked.append((score, n, x, y, visible, tuple(start) if start else ()))
        for _, n, x, y, old, start in sorted(ranked):
            new = self.replacement(x, y, old)
            if new:
                return q.validate_scenario(dict(id=self.id, layer=self.layers[n]["name"], cell=[x, y],
                                                old=0 if self.fill else old, new=new, spawn=list(start) or None))
        raise q.ProofError("No unprotected, visible-looking graphic target for this framing")

    def nearby_spawns(self, x, y):
        for dx, dy in ((3, 4), (3, 5), (3, 6), (3, 3), (-3, 4), (-3, 5), (2, 4), (4, 4)):
            sx, sy = x + dx, y + dy
            if not (1 <= sx < self.width - 1 and 1 <= sy < self.height - 1):
                continue
            index = sy * self.width + sx
            z = self.cells["height"][index]
            if self.nav[index] or self.cells["slope"][index] != 4 or not self.layers[0]["data"][index]:
                continue
            cx = min(self.width * 24 - 161, max(160, sx * 24 + 12))
            cy = max(-self.height * 16 + 121, min(-120, -(sy * 16 + 8 - z * 16) + 16))
            yield [sx, sy, z], (cx, cy)

    def replacement(self, x, y, old):
        counts = Counter(layer["data"][yy * self.width + xx] for layer in self.layers
                         for yy in range(max(0, y - 4), min(self.height, y + 5))
                         for xx in range(max(0, x - 4), min(self.width, x + 5)))
        local = sorted(self.gfx, key=lambda gid: (-counts[gid], abs(gid - old), gid))
        for gid in local:
            if gid != old:
                r, g, b = ImageChops.difference(self.gfx[old], self.gfx[gid]).split()
                if ImageChops.lighter(ImageChops.lighter(r, g), b).histogram()[0] <= 284:
                    return gid
        return None


def tile_images(path, tileset):
    q.require(tileset["tilewidth"] == 24 and tileset["tileheight"] == 16 and
              not tileset.get("margin", 0) and not tileset.get("spacing", 0), "Unsupported atlas geometry")
    animated = {v["id"] + 1 for v in tileset.get("tiles", []) if "animation" in v}
    columns = tileset["columns"]
    images = {}
    with Image.open(path) as src:
        image = src.convert("RGBA")
        for i in range(tileset["tilecount"]):
            if i + 1 in animated:
                continue
            left, top = i % columns * 24, i // columns * 16
            cell = image.crop((left, top, left + 24, top + 16))
            if cell.getchannel("A").histogram()[255] >= 276:
                images[i + 1] = cell.convert("RGB")
    return images


def new_attempt(directory):
    directory.mkdir(exist_ok=True)
    numbers = [int(path.name.removeprefix("attempt-")) for path in directory.glob("attempt-*")
               if re.fullmatch(r"attempt-\d+", path.name)]
    attempt = directory / f"attempt-{max(numbers, default=0) + 1}"
    attempt.mkdir()
    return attempt


def perform(args, work, generator, launcher, worlds, row, directory, scenarios):
    map_id = int(row["map"])
    attempt = new_attempt(directory)
    start = time.monotonic()
    variants = []
    try:
        selector = Selector(args.source, args.candidates, worlds, map_id, row["class"] != "replacement")
        write(attempt / "bundle.json", selector.hashes)
        scenario = scenarios[map_id] if args.mode == "official" else selector.predict()
        for variant in range(2 if args.mode == "candidate" else 1):
            evidence = attempt / f"variant-{variant + 1}"
            evidence.mkdir()
            write(evidence / "scenario.json", scenario)
            proof = {"scenario": scenario}
            tick = time.monotonic()
            try:
                with tempfile.TemporaryDirectory(prefix=f"map-{map_id}-", dir=work) as temp:
                    project = Path(temp) / "project"
                    clone(args.source, project, evidence)
                    proof["copy_seconds"] = round(time.monotonic() - tick, 3)
                    (project / ".qualification-copy").touch(exist_ok=False)
                    shutil.copyfile(args.gameplay / "Alundra.dll", project / "Alundra.dll")
                    q.prove(project, scenario, args, generator, launcher, evidence, proof)
                proof["status"] = "passed"
            except EXPECTED_ERRORS as error:
                proof.update(status="failed", error=f"{type(error).__name__}: {error}")
            proof["seconds"] = round(time.monotonic() - tick, 3)
            write(evidence / "proof.json", proof)
            variants.append({key: proof[key] for key in ("scenario", "status", "error", "changed_pixels",
                                                        "seconds", "copy_seconds") if key in proof})
            if proof["status"] == "passed" or proof.get("changed_pixels") != 0 or variant == 1:
                break
            scenario = selector.retry(proof)
        status = variants[-1]["status"]
        error = variants[-1].get("error")
    except EXPECTED_ERRORS as exc:
        status, error = "failed", f"{type(exc).__name__}: {exc}"
        write(attempt / "selection-error.json", {"error": error})
    result = dict(id=map_id, status=status, variants=variants, seconds=round(time.monotonic() - start, 3),
                  attempt=attempt.name, run=args.config_hash, files=digest_files(attempt))
    if error:
        result["error"] = error
    write(directory / "checkpoint.json", result)
    print(json.dumps({k: result[k] for k in ("id", "status", "seconds", "error") if k in result}), flush=True)


def completed(root, targets):
    config = q.sha(root / "run.json")
    results = {}
    for id in targets:
        directory = root / str(id)
        if (directory / "checkpoint.json").is_file():
            q.reject_link(directory)
            q.reject_link(directory / "checkpoint.json")
            results[id] = checkpoint(directory, id, config)[0]
    return results


def arguments():
    parser = argparse.ArgumentParser(description="Run or audit checkpoints for the Tiled catalogue.")
    for name in ("source", "candidates", "generator", "launcher", "gameplay", "sdk", "ref", "desktop_ref",
                 "baseline", "output", "scenarios"):
        parser.add_argument(f"--{name.replace('_', '-')}")
    parser.add_argument("--mode", choices=("candidate", "official", "audit"), required=True)
    parser.add_argument("--ids", help="Process these IDs only; the same run can be resumed with a different subset")
    parser.add_argument("--details", action="store_true", help="Include verified checkpoint details in an audit")
    parser.add_argument("--limit", type=int, default=25, help="Maximum new IDs per invocation")
    parser.add_argument("--seconds", type=int, default=1800, help="Stop starting new IDs after this many seconds")
    return parser, parser.parse_args()


def main():
    parser, args = arguments()
    try:
        q.require(args.output, "--output is required")
        args.output = q.absolute(args.output)
        if args.mode == "audit":
            data = q.read(args.output / "run.json")
            done = completed(args.output, data["ids"])
            print(json.dumps({"done": sorted(done), "passed": sorted(id for id, p in done.items() if p["status"] == "passed"),
                              "failed": {id: p["error"] for id, p in done.items() if p["status"] == "failed"},
                              "incomplete": sorted(set(data["ids"]) - done.keys()),
                              **({"results": done} if args.details else {})}, indent=2))
            return 0
        for name in (*DIRECTORIES, "baseline"):
            q.require(getattr(args, name), f"Missing --{name.replace('_', '-')}")
            setattr(args, name, q.absolute(getattr(args, name)))
        roots = [getattr(args, name) for name in DIRECTORIES]
        q.require(all(path.is_dir() for path in roots), "Inputs must be existing directories")
        q.separate(args.output, [*roots, q.REPO, args.baseline])
        scratch = q.absolute(tempfile.gettempdir())
        q.separate(args.output, [scratch])
        q.require(not any(scratch.is_relative_to(root) for root in [*roots, q.REPO]), "Unsafe scratch path")
        for root in roots[:4]:
            q.reject_links(root)
        args.output.mkdir(parents=True, exist_ok=True)
        q.reject_links(args.output)
        q.require(args.seconds > 0 and args.limit > 0, "Limits must be positive")
        rows, active = baseline(args.baseline)
        scenarios = {}
        if args.mode == "official":
            q.require(args.scenarios, "--scenarios is required in official mode")
            args.scenarios = q.absolute(args.scenarios)
            q.separate(args.output, [args.scenarios])
            raw = q.read(args.scenarios)
            scenarios = {s["id"]: q.validate_scenario(s) for s in raw}
            q.require(len(scenarios) == len(raw) and scenarios.keys() <= set(range(483)) - active,
                      "Official scenarios must be unique and inside the inactive catalogue")
        targets = sorted(scenarios) if args.mode == "official" else sorted(set(range(483)) - active)
        requested = set(map(int, args.ids.split(","))) if args.ids else set(targets)
        q.require(requested <= set(targets), "Requested IDs are not eligible for this run")
        inputs = {name: str(getattr(args, name)) for name in DIRECTORIES}
        gameplay = args.gameplay / "Alundra.dll"
        for file in (gameplay, args.gameplay / "CasaEngine.dll"):
            q.reject_link(file)
        engine_hash = q.sha(args.launcher / "CasaEngine.dll")
        q.require(engine_hash == q.sha(args.gameplay / "CasaEngine.dll"), "Engine mismatch between launcher and gameplay")
        worlds_path = args.source / "Maps" / "world-index.json"
        worlds = q.read(worlds_path)
        generator_sources = q.REPO / "alundra-project-generator"
        config = dict(mode=args.mode, ids=targets, inputs=inputs, baseline=q.sha(args.baseline), worlds=q.sha(worlds_path),
                      catalogue=q.sha(args.source / "AssetInfos.json"), settings=q.sha(args.source / "AlundraGame.json"),
                      generator=digest_files(args.generator), launcher=digest_files(args.launcher), engine=engine_hash,
                      candidate_sources={str(p.relative_to(generator_sources)): q.sha(p)
                                         for p in sorted(generator_sources.rglob("*.cs"))
                                         if p.parent == generator_sources or p.relative_to(generator_sources).parts[0]
                                         in ("Readers", "Text", "Writers")} if args.mode == "candidate" else {},
                      gameplay=q.sha(gameplay), tools={n: q.sha(q.TOOL / n) for n in
                      ("catalog.py", "qualify.py", "Capture.cs", "Candidate.cs")}, scenarios=list(scenarios.values()))
        with lock(q.absolute(scratch / "alundra-tiled-catalog-graphics.lock")), lock(args.output / "run.lock"):
            record = args.output / "run.json"
            if record.exists():
                q.require(q.read(record) == config, "Run inputs have changed; use a new output directory")
            else:
                write(record, config)
            args.config_hash = q.sha(record)
            done = completed(args.output, requested)
            pending = sorted(requested - done.keys())
            if not pending:
                return 0
            start = time.monotonic()
            with tempfile.TemporaryDirectory(prefix="tiled-catalog-", dir=scratch) as temp:
                work = Path(temp)
                generator, launcher = q.compile_tool(args, work, args.output / "build.log")
                for id in pending[:args.limit]:
                    if time.monotonic() - start >= args.seconds:
                        break
                    if (args.output / str(id)).exists():
                        q.reject_link(args.output / str(id))
                    perform(args, work, generator, launcher, worlds, rows[id], args.output / str(id), scenarios)
        return 0
    except EXPECTED_ERRORS as error:
        parser.exit(2, f"{type(error).__name__}: {error}\n")


if __name__ == "__main__":
    raise SystemExit(main())
